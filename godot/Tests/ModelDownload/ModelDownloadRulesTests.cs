using System;
using System.IO;
using System.Linq;
using G3MM4.ModelDownload;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.ModelDownload
{
    public class ModelDownloadRulesTests
    {
        private const long Size = 2_481_831_936;

        [Test]
        public void Partial_206_at_the_offset_appends()
        {
            var d = RangeResponseRules.Decide(100, 206, $"bytes 100-{Size - 1}/{Size}", Size - 100, Size);
            Assert.AreEqual(RangeDecisionKind.Append, d.Kind);
        }

        [Test]
        public void A_206_from_another_offset_discards_the_partial()
        {
            Assert.AreEqual(RangeDecisionKind.DiscardPartial, RangeResponseRules.Decide(100, 206, $"bytes 0-99/{Size}", 100, Size).Kind);
        }

        [Test]
        public void A_200_to_a_ranged_request_restarts_and_a_200_from_zero_appends()
        {
            Assert.AreEqual(RangeDecisionKind.Restart, RangeResponseRules.Decide(100, 200, null, Size, Size).Kind);
            Assert.AreEqual(RangeDecisionKind.Append, RangeResponseRules.Decide(0, 200, null, Size, Size).Kind);
            Assert.AreEqual(RangeDecisionKind.Append, RangeResponseRules.Decide(0, 200, null, -1, Size).Kind);
            Assert.AreEqual(RangeDecisionKind.Retry, RangeResponseRules.Decide(100, 200, null, -1, Size).Kind, "no proof of the whole file: keep the partial");
        }

        [Test]
        public void Another_size_on_the_server_is_a_hard_failure()
        {
            var a = RangeResponseRules.Decide(0, 200, null, Size + 1, Size);
            var b = RangeResponseRules.Decide(5, 206, $"bytes 5-9/{Size - 1}", 5, Size);
            var c = RangeResponseRules.Decide(Size, 416, "bytes */12", -1, Size);
            foreach (var d in new[] { a, b, c })
            {
                Assert.AreEqual(RangeDecisionKind.Fail, d.Kind);
                Assert.AreEqual(ModelDownloadFailure.ServerChanged, d.Failure);
            }
        }

        [Test]
        public void A_416_is_complete_at_the_end_and_a_retry_that_keeps_the_partial_before_it()
        {
            Assert.AreEqual(RangeDecisionKind.AlreadyComplete, RangeResponseRules.Decide(Size, 416, $"bytes */{Size}", -1, Size).Kind);
            Assert.AreEqual(RangeDecisionKind.Retry, RangeResponseRules.Decide(10, 416, null, -1, Size).Kind);
        }

        [TestCase(500, RangeDecisionKind.Retry)]
        [TestCase(503, RangeDecisionKind.Retry)]
        [TestCase(429, RangeDecisionKind.Retry)]
        [TestCase(408, RangeDecisionKind.Retry)]
        [TestCase(404, RangeDecisionKind.Fail)]
        [TestCase(403, RangeDecisionKind.Fail)]
        public void Status_codes(int status, RangeDecisionKind kind)
        {
            Assert.AreEqual(kind, RangeResponseRules.Decide(0, status, null, -1, Size).Kind);
        }

        [Test]
        public void A_206_without_a_readable_Content_Range_is_retried()
        {
            Assert.AreEqual(RangeDecisionKind.Retry, RangeResponseRules.Decide(0, 206, "garbage", -1, Size).Kind);
        }

        [TestCase("bytes 0-99/100", 0, 100)]
        [TestCase("bytes 5-9/*", 5, -1)]
        [TestCase("bytes */2000", -1, 2000)]
        [TestCase(" Bytes 7-8/9 ", 7, 9)]
        public void Parses_Content_Range(string header, long start, long total)
        {
            Assert.IsTrue(RangeResponseRules.TryParseContentRange(header, out long s, out long t));
            Assert.AreEqual(start, s);
            Assert.AreEqual(total, t);
        }

        [TestCase(null)]
        [TestCase("items 0-1/2")]
        [TestCase("bytes 0-1")]
        [TestCase("bytes */*")]
        public void Rejects_bad_Content_Range(string header)
        {
            Assert.IsFalse(RangeResponseRules.TryParseContentRange(header, out _, out _));
        }

        [Test]
        public void Header_lines_and_redirects()
        {
            var lines = new[] { "HTTP junk", "content-range: bytes 0-1/2", "Location:  https://cdn.test/a?x=%2F " };
            Assert.AreEqual("bytes 0-1/2", HttpHeaderLines.Find(lines, "Content-Range"));
            Assert.IsNull(HttpHeaderLines.Find(lines, "ETag"));
            Assert.AreEqual("https://cdn.test/a?x=%2F", HttpHeaderLines.ResolveRedirect("https://hf.co/x/y", HttpHeaderLines.Find(lines, "location")));
            Assert.AreEqual("https://hf.co/api/z", HttpHeaderLines.ResolveRedirect("https://hf.co/x/y", "/api/z"));
            Assert.IsNull(HttpHeaderLines.ResolveRedirect("https://hf.co/x", " "));
            Assert.IsTrue(HttpHeaderLines.IsRedirect(302));
            Assert.IsFalse(HttpHeaderLines.IsRedirect(304));
        }

        [Test]
        public void Backoff_doubles_up_to_thirty_seconds()
        {
            CollectionAssert.AreEqual(new[] { 0.0, 1, 2, 4, 8, 16, 30, 30 },
                new[] { 0, 1, 2, 3, 4, 5, 6, 40 }.Select(a => RetryBackoff.Delay(a).TotalSeconds));
        }

        [Test]
        public void Resume_plan()
        {
            Assert.AreEqual(ResumePlan.StartFresh, ModelFiles.Plan(0, 10));
            Assert.AreEqual(ResumePlan.Resume, ModelFiles.Plan(4, 10));
            Assert.AreEqual(ResumePlan.VerifyOnly, ModelFiles.Plan(10, 10));
            Assert.AreEqual(ResumePlan.DiscardOversized, ModelFiles.Plan(11, 10));
        }

        [Test]
        public void Space_needed_is_what_is_missing_plus_the_margin()
        {
            Assert.AreEqual(1100, ModelFiles.BytesNeeded(1000, 0, 100));
            Assert.AreEqual(500, ModelFiles.BytesNeeded(1000, 600, 100));
            Assert.AreEqual(100, ModelFiles.BytesNeeded(1000, 5000, 100));
        }

        [Test]
        public void Files_live_next_to_each_other_and_installed_means_the_pinned_size()
        {
            string dir = Path.Combine(Path.GetTempPath(), "g3mm4-files-" + Guid.NewGuid().ToString("N"));
            try
            {
                var files = new ModelFiles(dir, "Models/m.litertlm");
                Assert.AreEqual(Path.Combine(dir, "Models", "m.litertlm"), files.FinalPath);
                Assert.AreEqual(files.FinalPath + ".part", files.PartPath);
                Assert.IsFalse(files.IsInstalled(3));
                Directory.CreateDirectory(files.Directory);
                File.WriteAllBytes(files.FinalPath, new byte[2]);
                Assert.IsFalse(files.IsInstalled(3));
                File.WriteAllBytes(files.FinalPath, new byte[3]);
                Assert.IsTrue(files.IsInstalled(3));
                files.SetPaused(true);
                Assert.IsTrue(files.IsPaused);
                File.WriteAllBytes(files.PartPath, new byte[1]);
                files.DeletePartial();
                Assert.IsFalse(files.HasPartial);
                Assert.IsFalse(files.IsPaused);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
