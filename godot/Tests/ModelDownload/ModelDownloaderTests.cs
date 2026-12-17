using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using G3MM4.ModelDownload;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.ModelDownload
{
    public class ModelDownloaderTests
    {
        private string _dir;
        private byte[] _content;
        private ModelDownloadSpec _spec;
        private ModelFiles _files;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "g3mm4-dl-" + Guid.NewGuid().ToString("N"));
            _content = new byte[10_000];
            new Random(7).NextBytes(_content);
            _spec = new ModelDownloadSpec
            {
                Url = FakeRangeSource.Origin,
                RelativePath = "Models/model.bin",
                SizeBytes = _content.Length,
                Sha256 = Convert.ToHexString(SHA256.HashData(_content)),
                MaxRetries = 3
            };
            _files = new ModelFiles(_dir, _spec.RelativePath);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private ModelDownloader Downloader(IHttpRangeSource source, Action<TimeSpan> onSleep = null)
        {
            double t = 0;
            return new ModelDownloader(_spec, _files, source)
            {
                Now = () => t += 0.1,
                Sleep = (delay, ct) => { onSleep?.Invoke(delay); ct.ThrowIfCancellationRequested(); }
            };
        }

        private void AssertInstalled()
        {
            CollectionAssert.AreEqual(_content, File.ReadAllBytes(_files.FinalPath));
            Assert.IsFalse(File.Exists(_files.PartPath));
        }

        [Test]
        public void Downloads_verifies_and_renames_into_place()
        {
            var d = Downloader(new FakeRangeSource(_content));
            Assert.AreEqual(ModelDownloadPhase.Completed, d.Run(CancellationToken.None));
            AssertInstalled();
            Assert.AreEqual(1f, d.Snapshot.Fraction);
        }

        [Test]
        public void Follows_the_redirect_and_starts_again_from_the_pinned_url_after_a_drop()
        {
            var source = new FakeRangeSource(_content) { RedirectFirst = true };
            source.DropAfter.Enqueue(4000);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
            var urls = source.Requests.Select(r => r.url).ToArray();
            CollectionAssert.AreEqual(new[] { FakeRangeSource.Origin, FakeRangeSource.Cdn, FakeRangeSource.Origin, FakeRangeSource.Cdn }, urls);
            Assert.AreEqual(4000, source.Requests[3].offset);
        }

        [Test]
        public void Dropped_connections_resume_from_the_bytes_on_disk()
        {
            var source = new FakeRangeSource(_content);
            source.DropAfter.Enqueue(2500);
            source.DropAfter.Enqueue(3000);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
            CollectionAssert.AreEqual(new long[] { 0, 2500, 5500 }, source.Requests.Select(r => r.offset).ToArray());
        }

        [Test]
        public void A_partial_left_by_a_killed_app_is_resumed_on_the_next_run()
        {
            Directory.CreateDirectory(_files.Directory);
            File.WriteAllBytes(_files.PartPath, _content.Take(6000).ToArray());
            var source = new FakeRangeSource(_content);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
            Assert.AreEqual(6000, source.Requests.Single().offset);
        }

        [Test]
        public void A_server_that_ignores_Range_restarts_the_file_cleanly()
        {
            Directory.CreateDirectory(_files.Directory);
            File.WriteAllBytes(_files.PartPath, new byte[6000]);   // garbage that must not survive
            var source = new FakeRangeSource(_content) { IgnoreRange = true };
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
        }

        [Test]
        public void An_oversized_partial_is_discarded_before_downloading()
        {
            Directory.CreateDirectory(_files.Directory);
            File.WriteAllBytes(_files.PartPath, new byte[_content.Length + 10]);
            var source = new FakeRangeSource(_content);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
            Assert.AreEqual(0, source.Requests.Single().offset);
        }

        [Test]
        public void A_full_size_partial_is_only_verified()
        {
            Directory.CreateDirectory(_files.Directory);
            File.WriteAllBytes(_files.PartPath, _content);
            var source = new FakeRangeSource(_content);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
            Assert.IsEmpty(source.Requests);
        }

        [Test]
        public void A_wrong_hash_deletes_the_file_and_leaves_no_final()
        {
            _spec.Sha256 = new string('0', 64);
            var d = Downloader(new FakeRangeSource(_content));
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.HashMismatch, d.Snapshot.Failure);
            Assert.IsFalse(File.Exists(_files.PartPath));
            Assert.IsFalse(File.Exists(_files.FinalPath));
        }

        [Test]
        public void An_installed_model_is_not_requested_again()
        {
            Directory.CreateDirectory(_files.Directory);
            File.WriteAllBytes(_files.FinalPath, _content);
            var source = new FakeRangeSource(_content);
            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            Assert.IsEmpty(source.Requests);
        }

        [Test]
        public void Outages_back_off_then_give_up_keeping_the_partial()
        {
            var source = new FakeRangeSource(_content);
            source.DropAfter.Enqueue(1000);
            var delays = new System.Collections.Generic.List<TimeSpan>();
            // After the first 1000 bytes every request fails.
            var d = new ModelDownloader(_spec, _files, new FailingAfterFirst(source)) { Sleep = (t, ct) => delays.Add(t) };
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.NetworkGaveUp, d.Snapshot.Failure);
            Assert.AreEqual(1000, new FileInfo(_files.PartPath).Length);
            // 1 + 2 + 4 s, waited in one-second steps so the screen counts down.
            CollectionAssert.AreEqual(new[] { 1.0, 1, 1, 1, 1, 1, 1 }, delays.Select(x => x.TotalSeconds).ToArray());
        }

        [Test]
        public void A_different_file_on_the_server_fails_without_retrying()
        {
            var source = new FakeRangeSource(_content) { AnnouncedTotal = _content.Length + 1 };
            var d = Downloader(source);
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.ServerChanged, d.Snapshot.Failure);
            Assert.AreEqual(1, source.Requests.Count);
        }

        [Test]
        public void Not_found_fails_and_server_errors_retry()
        {
            var notFound = Downloader(new FakeRangeSource(_content) { ForcedStatus = 404 });
            Assert.AreEqual(ModelDownloadPhase.Failed, notFound.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.HttpError, notFound.Snapshot.Failure);

            var busy = new FakeRangeSource(_content) { ForcedStatus = 503 };
            var d = Downloader(busy);
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.NetworkGaveUp, d.Snapshot.Failure);
            Assert.AreEqual(_spec.MaxRetries + 1, busy.Requests.Count);
        }

        [Test]
        public void Cancelling_stops_and_keeps_the_partial()
        {
            using var cts = new CancellationTokenSource();
            var source = new FakeRangeSource(_content);
            source.DropAfter.Enqueue(3000);
            var d = new ModelDownloader(_spec, _files, source) { Sleep = (t, ct) => { cts.Cancel(); ct.ThrowIfCancellationRequested(); } };
            Assert.AreEqual(ModelDownloadPhase.Stopped, d.Run(cts.Token));
            Assert.AreEqual(3000, new FileInfo(_files.PartPath).Length);
            Assert.IsFalse(File.Exists(_files.FinalPath));
        }

        [Test]
        public void An_unexpected_error_is_reported_with_its_type()
        {
            var d = Downloader(new ThrowingSource(new InvalidOperationException("boom")));
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.Unexpected, d.Snapshot.Failure);
            Assert.AreEqual("InvalidOperationException: boom", d.Snapshot.Error);
        }

        [Test]
        public void A_hash_that_crashes_deletes_the_partial_so_a_retry_starts_over()
        {
            var source = new FakeRangeSource(_content);
            var d = Downloader(source);
            d.Hash = (path, size, ct) => throw new CryptographicException("no provider");
            Assert.AreEqual(ModelDownloadPhase.Failed, d.Run(CancellationToken.None));
            Assert.AreEqual(ModelDownloadFailure.Unexpected, d.Snapshot.Failure);
            StringAssert.Contains("CryptographicException", d.Snapshot.Error);
            Assert.IsFalse(File.Exists(_files.PartPath));

            Assert.AreEqual(ModelDownloadPhase.Completed, Downloader(source).Run(CancellationToken.None));
            AssertInstalled();
        }

        [Test]
        public void Retries_count_down_on_the_snapshot()
        {
            var source = new FakeRangeSource(_content) { FailNextOpens = 3 };
            var seen = new System.Collections.Generic.List<double>();
            ModelDownloader d = null;
            d = new ModelDownloader(_spec, _files, source) { Sleep = (t, ct) => seen.Add(d.Snapshot.RetryInSeconds) };
            Assert.AreEqual(ModelDownloadPhase.Completed, d.Run(CancellationToken.None));
            CollectionAssert.AreEqual(new[] { 1.0, 2, 1, 4, 3, 2, 1 }, seen);
        }

        private sealed class ThrowingSource : IHttpRangeSource
        {
            private readonly Exception _error;
            public ThrowingSource(Exception error) { _error = error; }
            public IHttpRangeResponse Open(string url, long offset, CancellationToken ct) => throw _error;
        }

        private sealed class FailingAfterFirst : IHttpRangeSource
        {
            private readonly FakeRangeSource _inner;
            private bool _served;
            public FailingAfterFirst(FakeRangeSource inner) { _inner = inner; }

            public IHttpRangeResponse Open(string url, long offset, CancellationToken ct)
            {
                if (_served) throw new HttpSourceException("network unreachable");
                _served = true;
                return _inner.Open(url, offset, ct);
            }
        }
    }
}
