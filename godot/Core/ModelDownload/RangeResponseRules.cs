using System.Globalization;

namespace G3MM4.ModelDownload
{
    public enum RangeDecisionKind
    {
        /// <summary>The body continues the partial file at the requested offset.</summary>
        Append,
        /// <summary>The server ignored Range and sends the whole file: truncate and write from 0.</summary>
        Restart,
        /// <summary>Nothing left to send (416 with the partial already full size): verify it.</summary>
        AlreadyComplete,
        /// <summary>The partial does not match what the server offers: delete it and retry from 0.</summary>
        DiscardPartial,
        /// <summary>Worth trying again later (5xx, 429, 408, malformed answer).</summary>
        Retry,
        /// <summary>Will not get better by retrying (404, 403, a different file on the server).</summary>
        Fail
    }

    public readonly struct RangeDecision
    {
        public RangeDecision(RangeDecisionKind kind, ModelDownloadFailure failure = ModelDownloadFailure.None, string reason = null)
        {
            Kind = kind;
            Failure = failure;
            Reason = reason;
        }

        public RangeDecisionKind Kind { get; }
        public ModelDownloadFailure Failure { get; }
        public string Reason { get; }
    }

    /// <summary>What to do with a (non-redirect) answer to a ranged GET of a file of known size.</summary>
    public static class RangeResponseRules
    {
        public static RangeDecision Decide(long offset, int status, string contentRange, long contentLength, long expectedSize)
        {
            switch (status)
            {
                case 206:
                    if (!TryParseContentRange(contentRange, out long start, out long total))
                        return new RangeDecision(RangeDecisionKind.Retry, reason: $"206 with an unreadable Content-Range '{contentRange}'");
                    if (total >= 0 && total != expectedSize)
                        return Changed($"the server's file is {total} bytes, expected {expectedSize}");
                    if (start != offset)
                        return new RangeDecision(RangeDecisionKind.DiscardPartial, reason: $"asked from byte {offset}, got {start}");
                    return new RangeDecision(RangeDecisionKind.Append);

                case 200:
                    if (contentLength >= 0 && contentLength != expectedSize)
                        return Changed($"the server's file is {contentLength} bytes, expected {expectedSize}");
                    if (offset == 0) return new RangeDecision(RangeDecisionKind.Append);
                    // Throwing away the partial needs proof the whole pinned file is coming.
                    return contentLength == expectedSize
                        ? new RangeDecision(RangeDecisionKind.Restart)
                        : new RangeDecision(RangeDecisionKind.Retry, reason: "200 without Content-Length to a ranged request");

                case 416:
                    if (TryParseContentRange(contentRange, out _, out long size) && size >= 0 && size != expectedSize)
                        return Changed($"the server's file is {size} bytes, expected {expectedSize}");
                    // Before the end, a 416 is the server's confusion, not proof the partial is bad: keep it.
                    return offset >= expectedSize
                        ? new RangeDecision(RangeDecisionKind.AlreadyComplete)
                        : new RangeDecision(RangeDecisionKind.Retry, reason: "416 before the end of the file");
            }

            if (status == 408 || status == 429 || status >= 500)
                return new RangeDecision(RangeDecisionKind.Retry, ModelDownloadFailure.HttpError, $"HTTP {status}");
            return new RangeDecision(RangeDecisionKind.Fail, ModelDownloadFailure.HttpError, $"HTTP {status}");
        }

        /// <summary>"bytes 100-199/2000", "bytes 100-199/*" (total -1) or "bytes */2000" (start -1).</summary>
        public static bool TryParseContentRange(string header, out long start, out long total)
        {
            start = -1;
            total = -1;
            if (string.IsNullOrWhiteSpace(header)) return false;
            string h = header.Trim();
            if (!h.StartsWith("bytes", System.StringComparison.OrdinalIgnoreCase)) return false;
            h = h.Substring(5).Trim();
            int slash = h.IndexOf('/');
            if (slash < 0) return false;
            string range = h.Substring(0, slash).Trim();
            string size = h.Substring(slash + 1).Trim();
            if (size != "*" && !long.TryParse(size, NumberStyles.None, CultureInfo.InvariantCulture, out total)) return false;
            if (range == "*") return total >= 0;
            int dash = range.IndexOf('-');
            if (dash <= 0) return false;
            return long.TryParse(range.Substring(0, dash), NumberStyles.None, CultureInfo.InvariantCulture, out start)
                && long.TryParse(range.Substring(dash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out _);
        }

        private static RangeDecision Changed(string reason) =>
            new RangeDecision(RangeDecisionKind.Fail, ModelDownloadFailure.ServerChanged, reason);
    }
}
