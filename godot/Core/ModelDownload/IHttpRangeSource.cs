using System;
using System.Threading;

namespace G3MM4.ModelDownload
{
    /// <summary>
    /// One HTTP GET, optionally from a byte offset. The game implements it with Godot's HTTPClient;
    /// tests fake it. Redirects are not followed here: <see cref="ModelDownloader"/> follows them so
    /// every attempt starts again from the pinned URL (the CDN's signed URL expires).
    /// </summary>
    public interface IHttpRangeSource
    {
        /// <summary>
        /// Sends the request (with <c>Range: bytes=offset-</c> when offset &gt; 0) and returns once
        /// the status and headers arrived. Network failures throw <see cref="HttpSourceException"/>.
        /// </summary>
        IHttpRangeResponse Open(string url, long offset, CancellationToken ct);
    }

    public interface IHttpRangeResponse : IDisposable
    {
        int StatusCode { get; }
        /// <summary>The header's value (case-insensitive name), or null when absent.</summary>
        string Header(string name);
        /// <summary>
        /// The next piece of the body; an empty array at its end. A stalled or dropped connection
        /// throws <see cref="HttpSourceException"/>.
        /// </summary>
        byte[] ReadChunk(CancellationToken ct);
    }

    /// <summary>A transport failure (DNS, TLS, reset, stall). Retryable unless said otherwise.</summary>
    public sealed class HttpSourceException : Exception
    {
        public HttpSourceException(string message, bool retryable = true) : base(message) { Retryable = retryable; }
        public bool Retryable { get; }
    }
}
