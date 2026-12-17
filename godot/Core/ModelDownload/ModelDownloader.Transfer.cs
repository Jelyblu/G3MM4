using System.IO;
using System.Threading;

namespace G3MM4.ModelDownload
{
    /// <summary>One connection: follow redirects, decide what the answer means, append its body.</summary>
    public sealed partial class ModelDownloader
    {
        private const long SyncEveryBytes = 64L * 1024 * 1024;

        private struct TransferResult
        {
            public long BytesWritten;
            public bool Complete;
            public bool Discarded;
            public ModelDownloadFailure Failure;
            public string Error;
        }

        private TransferResult TransferOnce(long offset, CancellationToken ct)
        {
            using var response = OpenFollowingRedirects(offset, ct);
            var decision = RangeResponseRules.Decide(offset, response.StatusCode,
                response.Header("Content-Range"), ParseLength(response.Header("Content-Length")), _spec.SizeBytes);

            switch (decision.Kind)
            {
                case RangeDecisionKind.AlreadyComplete:
                    return new TransferResult { Complete = true };
                case RangeDecisionKind.Fail:
                    return new TransferResult { Failure = decision.Failure, Error = decision.Reason };
                case RangeDecisionKind.Retry:
                    throw new HttpSourceException(decision.Reason);
                case RangeDecisionKind.DiscardPartial:
                    File.Delete(_files.PartPath);
                    _meter.Reset();
                    return new TransferResult { Discarded = true, Error = decision.Reason };
            }

            long start = decision.Kind == RangeDecisionKind.Restart ? 0 : offset;
            if (start == 0) _meter.Reset();
            var mode = start == 0 ? FileMode.Create : FileMode.Append;
            long written = 0, sinceSync = 0;
            using (var file = new FileStream(_files.PartPath, mode, FileAccess.Write, FileShare.Read, 1 << 20))
            {
                try
                {
                    while (true)
                    {
                        ct.ThrowIfCancellationRequested();
                        byte[] chunk = response.ReadChunk(ct);
                        if (chunk == null || chunk.Length == 0) break;
                        if (start + written + chunk.Length > _spec.SizeBytes)
                        {
                            file.Dispose();
                            File.Delete(_files.PartPath);
                            return new TransferResult { Failure = ModelDownloadFailure.ServerChanged, Error = $"the server sent more than {_spec.SizeBytes} bytes" };
                        }
                        file.Write(chunk, 0, chunk.Length);
                        written += chunk.Length;
                        // Regular syncs keep the final one (on pause, cancel or a drop) short.
                        if ((sinceSync += chunk.Length) >= SyncEveryBytes) { file.Flush(flushToDisk: true); sinceSync = 0; }
                        Publish(ModelDownloadPhase.Downloading, start + written);
                    }
                }
                finally
                {
                    // Whatever arrived is kept on disk so a killed app resumes from it.
                    if (file.CanWrite) file.Flush(flushToDisk: true);
                }
            }
            return new TransferResult { BytesWritten = written };
        }

        private IHttpRangeResponse OpenFollowingRedirects(long offset, CancellationToken ct)
        {
            string url = _spec.Url;
            for (int hop = 0; hop <= MaxRedirects; hop++)
            {
                var response = _http.Open(url, offset, ct);
                if (!HttpHeaderLines.IsRedirect(response.StatusCode)) return response;
                string next = HttpHeaderLines.ResolveRedirect(url, response.Header("Location"));
                response.Dispose();
                if (next == null) throw new HttpSourceException($"redirect {response.StatusCode} without a Location");
                url = next;
            }
            throw new HttpSourceException($"more than {MaxRedirects} redirects", retryable: false);
        }

        private static long ParseLength(string header) =>
            long.TryParse(header, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long v) ? v : -1;
    }
}
