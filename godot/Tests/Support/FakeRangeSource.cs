using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.ModelDownload;

namespace G3MM4.Tests.Support
{
    /// <summary>
    /// In-memory HTTP server for one file. Knobs reproduce what a phone meets: a redirect to a CDN,
    /// a connection that drops after N bytes, a server that ignores Range, outages, a different file.
    /// </summary>
    public sealed class FakeRangeSource : IHttpRangeSource
    {
        public const string Origin = "https://example.test/model.bin";
        public const string Cdn = "https://cdn.example.test/signed/model.bin?sig=a%2Fb";

        private readonly byte[] _content;

        public FakeRangeSource(byte[] content) { _content = content; }

        public bool RedirectFirst { get; set; }
        public bool IgnoreRange { get; set; }
        public int ChunkSize { get; set; } = 1000;
        /// <summary>Per request, bytes sent before the connection drops (consumed in order).</summary>
        public Queue<long> DropAfter { get; } = new Queue<long>();
        /// <summary>Requests that fail before any answer (consumed first).</summary>
        public int FailNextOpens { get; set; }
        /// <summary>Status to answer for every request instead of the file.</summary>
        public int? ForcedStatus { get; set; }
        /// <summary>Total announced in Content-Range / Content-Length, when it differs from the content.</summary>
        public long? AnnouncedTotal { get; set; }

        public List<(string url, long offset)> Requests { get; } = new List<(string, long)>();

        public IHttpRangeResponse Open(string url, long offset, CancellationToken ct)
        {
            Requests.Add((url, offset));
            if (FailNextOpens > 0) { FailNextOpens--; throw new HttpSourceException("connection refused"); }
            if (RedirectFirst && url == Origin) return new Response(302, new Dictionary<string, string> { ["Location"] = Cdn });
            if (ForcedStatus.HasValue) return new Response(ForcedStatus.Value, new Dictionary<string, string>());

            long total = AnnouncedTotal ?? _content.Length;
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (offset > 0 && !IgnoreRange)
            {
                if (offset >= _content.Length)
                {
                    headers["Content-Range"] = $"bytes */{total}";
                    return new Response(416, headers);
                }
                headers["Content-Range"] = $"bytes {offset}-{_content.Length - 1}/{total}";
                headers["Content-Length"] = (_content.Length - offset).ToString();
                return new Response(206, headers, _content, offset, Drop(), ChunkSize);
            }
            headers["Content-Length"] = total.ToString();
            return new Response(200, headers, _content, 0, Drop(), ChunkSize);
        }

        private long Drop() => DropAfter.Count > 0 ? DropAfter.Dequeue() : long.MaxValue;

        private sealed class Response : IHttpRangeResponse
        {
            private readonly Dictionary<string, string> _headers;
            private readonly byte[] _content;
            private readonly int _chunk;
            private long _position;
            private long _budget;

            public Response(int status, Dictionary<string, string> headers, byte[] content = null, long start = 0, long budget = 0, int chunk = 1)
            {
                StatusCode = status;
                _headers = headers;
                _content = content ?? Array.Empty<byte>();
                _position = start;
                _budget = budget;
                _chunk = chunk;
            }

            public int StatusCode { get; }

            public string Header(string name) => _headers.TryGetValue(name, out var v) ? v : null;

            public byte[] ReadChunk(CancellationToken ct)
            {
                if (_position >= _content.Length) return Array.Empty<byte>();
                if (_budget <= 0) throw new HttpSourceException("connection reset");
                int n = (int)Math.Min(Math.Min(_chunk, _budget), _content.Length - _position);
                var piece = new byte[n];
                Array.Copy(_content, _position, piece, 0, n);
                _position += n;
                _budget -= n;
                return piece;
            }

            public void Dispose() { }
        }
    }
}
