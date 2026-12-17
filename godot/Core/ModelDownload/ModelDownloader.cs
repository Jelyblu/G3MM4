using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace G3MM4.ModelDownload
{
    /// <summary>
    /// Downloads one pinned file to a <c>.part</c> next to its final name, resuming with HTTP Range,
    /// retrying network failures with backoff, then checks its SHA-256 and renames it into place.
    /// <see cref="Run"/> blocks (call it on a worker thread); <see cref="Snapshot"/> can be read
    /// from any thread. Cancelling stops it and keeps the partial for the next run.
    /// </summary>
    public sealed partial class ModelDownloader
    {
        private readonly IModelDownloadSpec _spec;
        private readonly ModelFiles _files;
        private readonly IHttpRangeSource _http;
        private readonly TransferRateMeter _meter = new TransferRateMeter();
        private volatile ModelDownloadSnapshot _snapshot = ModelDownloadSnapshot.Idle;

        public ModelDownloader(IModelDownloadSpec spec, ModelFiles files, IHttpRangeSource http)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _http = http ?? throw new ArgumentNullException(nameof(http));
            var clock = Stopwatch.StartNew();
            Now = () => clock.Elapsed.TotalSeconds;
            Hash = HashFile;
        }

        /// <summary>SHA-256 (lowercase hex) of a file of the given size; tests replace it to make it fail.</summary>
        public Func<string, long, CancellationToken, string> Hash { get; set; }

        public ModelDownloadSnapshot Snapshot => _snapshot;

        /// <summary>Seconds on a monotonic clock; tests replace it.</summary>
        public Func<double> Now { get; set; }

        /// <summary>Waits between attempts; tests replace it so retries do not sleep.</summary>
        public Action<TimeSpan, CancellationToken> Sleep { get; set; } = (delay, ct) =>
        {
            ct.WaitHandle.WaitOne(delay);
            ct.ThrowIfCancellationRequested();
        };

        public int MaxRedirects { get; set; } = 5;

        public ModelDownloadPhase Run(CancellationToken ct)
        {
            try
            {
                Directory.CreateDirectory(_files.Directory);
                if (_files.IsInstalled(_spec.SizeBytes)) return Finish(ModelDownloadPhase.Completed, _spec.SizeBytes);
                _files.SetPaused(false);
                // Fail at minute 0, not after 2.5 GB, if the device cannot hash at all.
                CheckHashing();
                if (!DownloadAllBytes(ct)) return _snapshot.Phase;
                return Verify(ct);
            }
            catch (OperationCanceledException)
            {
                return Finish(ModelDownloadPhase.Stopped, _files.PartBytes);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return Fail(ModelDownloadFailure.Storage, ex.Message);
            }
            catch (Exception ex)
            {
                return Fail(ModelDownloadFailure.Unexpected, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>Deletes the partial and the pause marker. Only while no <see cref="Run"/> is active.</summary>
        public void DiscardPartial() => _files.DeletePartial();

        // True when the .part holds every byte; false after publishing a failure.
        private bool DownloadAllBytes(CancellationToken ct)
        {
            int failures = 0;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                long part = _files.PartBytes;
                switch (ModelFiles.Plan(part, _spec.SizeBytes))
                {
                    case ResumePlan.VerifyOnly: return true;
                    case ResumePlan.DiscardOversized: File.Delete(_files.PartPath); part = 0; break;
                }

                Publish(ModelDownloadPhase.Connecting, part);
                string error;
                try
                {
                    var result = TransferOnce(part, ct);
                    if (result.Failure != ModelDownloadFailure.None) { Fail(result.Failure, result.Error); return false; }
                    if (result.Complete || _files.PartBytes >= _spec.SizeBytes) return true;
                    if (result.Discarded) { failures++; error = result.Error; }
                    else if (result.BytesWritten > 0) { failures = 0; continue; }
                    else { failures++; error = result.Error ?? "the connection closed before any data"; }
                }
                catch (HttpSourceException ex) when (ex.Retryable)
                {
                    // A drop after some bytes is a fresh failure, not one more of a streak.
                    failures = _files.PartBytes > part ? 1 : failures + 1;
                    error = ex.Message;
                }
                catch (HttpSourceException ex)
                {
                    Fail(ModelDownloadFailure.HttpError, ex.Message);
                    return false;
                }

                if (failures > _spec.MaxRetries) { Fail(ModelDownloadFailure.NetworkGaveUp, error); return false; }
                WaitBeforeRetry(failures, error, ct);
            }
        }

        // Waits in one-second steps so the screen counts down.
        private void WaitBeforeRetry(int failures, string error, CancellationToken ct)
        {
            _meter.Reset();
            long downloaded = _files.PartBytes;
            for (TimeSpan left = RetryBackoff.Delay(failures); left > TimeSpan.Zero; left -= RetryStep)
            {
                _snapshot = new ModelDownloadSnapshot
                {
                    Phase = ModelDownloadPhase.WaitingToRetry,
                    Downloaded = downloaded,
                    Total = _spec.SizeBytes,
                    Attempt = failures,
                    RetryInSeconds = left.TotalSeconds,
                    Error = error
                };
                Sleep(left < RetryStep ? left : RetryStep, ct);
            }
        }

        private static readonly TimeSpan RetryStep = TimeSpan.FromSeconds(1);

        private void Publish(ModelDownloadPhase phase, long downloaded)
        {
            _meter.Add(Now(), downloaded);
            _snapshot = new ModelDownloadSnapshot
            {
                Phase = phase,
                Downloaded = downloaded,
                Total = _spec.SizeBytes,
                BytesPerSecond = _meter.BytesPerSecond,
                EtaSeconds = _meter.EtaSeconds(_spec.SizeBytes - downloaded)
            };
        }

        private ModelDownloadPhase Finish(ModelDownloadPhase phase, long downloaded)
        {
            _snapshot = new ModelDownloadSnapshot { Phase = phase, Downloaded = downloaded, Total = _spec.SizeBytes, VerifyFraction = phase == ModelDownloadPhase.Completed ? 1f : 0f };
            return phase;
        }

        private ModelDownloadPhase Fail(ModelDownloadFailure failure, string error)
        {
            _snapshot = new ModelDownloadSnapshot
            {
                Phase = ModelDownloadPhase.Failed,
                Failure = failure,
                Downloaded = _files.PartBytes,
                Total = _spec.SizeBytes,
                Error = error
            };
            return ModelDownloadPhase.Failed;
        }
    }
}
