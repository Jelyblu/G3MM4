using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using G3MM4.ModelDownload;
using Godot;

namespace G3MM4.Game.ModelDownload
{
    /// <summary>
    /// <see cref="IHttpRangeSource"/> over Godot's HTTPClient, driven by polling on the download's
    /// worker thread. Godot's client rather than .NET's HttpClient: it carries its own TLS stack and
    /// certificate bundle, which work the same in the editor and in the Android export, while .NET's
    /// TLS on Android goes through the Java crypto providers that a Godot app does not set up like a
    /// .NET Android app does. The body is handed out in chunks and written straight to disk.
    /// </summary>
    public sealed class GodotRangeHttpSource : IHttpRangeSource
    {
        /// <summary>No byte for this long ends the connection with a retryable error.</summary>
        public double StallTimeoutSeconds { get; set; } = 30;
        public double ConnectTimeoutSeconds { get; set; } = 30;
        public int ReadChunkBytes { get; set; } = 256 * 1024;

        public IHttpRangeResponse Open(string url, long offset, CancellationToken ct)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
                throw new HttpSourceException($"not an http(s) URL: {url}", retryable: false);

            var client = new Godot.HttpClient { ReadChunkSize = ReadChunkBytes };
            try
            {
                using var tls = uri.Scheme == "https" ? TlsOptions.Client() : null;
                Error err = client.ConnectToHost(uri.Host, uri.Port, tls);
                if (err != Error.Ok) throw new HttpSourceException($"cannot connect to {uri.Host}: {err}");
                WaitWhile(client, ct, ConnectTimeoutSeconds, Godot.HttpClient.Status.Resolving, Godot.HttpClient.Status.Connecting);
                Expect(client, uri.Host, Godot.HttpClient.Status.Connected);

                var headers = new List<string> { "User-Agent: G3MM4", "Accept: */*", "Accept-Encoding: identity" };
                if (offset > 0) headers.Add($"Range: bytes={offset}-");
                err = client.Request(Godot.HttpClient.Method.Get, PathAndQuery(url), headers.ToArray());
                if (err != Error.Ok) throw new HttpSourceException($"request to {uri.Host} failed: {err}");
                WaitWhile(client, ct, ConnectTimeoutSeconds, Godot.HttpClient.Status.Requesting);
                if (!client.HasResponse()) Expect(client, uri.Host, Godot.HttpClient.Status.Body);
                return new Response(client, StallTimeoutSeconds);
            }
            catch
            {
                client.Close();
                client.Dispose();
                throw;
            }
        }

        // The raw path and query: Uri would re-serialise the escaping of a signed CDN query.
        private static string PathAndQuery(string url)
        {
            int slash = url.IndexOf('/', url.IndexOf("://", StringComparison.Ordinal) + 3);
            string rest = slash < 0 ? "/" : url.Substring(slash);
            int hash = rest.IndexOf('#');
            return hash < 0 ? rest : rest.Substring(0, hash);
        }

        private static void WaitWhile(Godot.HttpClient client, CancellationToken ct, double timeout, params Godot.HttpClient.Status[] busy)
        {
            var clock = Stopwatch.StartNew();
            while (Array.IndexOf(busy, client.GetStatus()) >= 0)
            {
                ct.ThrowIfCancellationRequested();
                if (clock.Elapsed.TotalSeconds > timeout) throw new HttpSourceException($"timed out ({client.GetStatus()})");
                client.Poll();
                Thread.Sleep(5);
            }
        }

        private static void Expect(Godot.HttpClient client, string host, Godot.HttpClient.Status wanted)
        {
            var status = client.GetStatus();
            if (status != wanted && !(wanted == Godot.HttpClient.Status.Connected && status == Godot.HttpClient.Status.Body))
                throw new HttpSourceException($"{host}: {status}");
        }

        private sealed class Response : IHttpRangeResponse
        {
            private readonly Godot.HttpClient _client;
            private readonly string[] _headers;
            private readonly double _stall;

            public Response(Godot.HttpClient client, double stallSeconds)
            {
                _client = client;
                _stall = stallSeconds;
                StatusCode = client.GetResponseCode();
                _headers = client.GetResponseHeaders();
            }

            public int StatusCode { get; }

            public string Header(string name) => HttpHeaderLines.Find(_headers, name);

            public byte[] ReadChunk(CancellationToken ct)
            {
                var idle = Stopwatch.StartNew();
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    var status = _client.GetStatus();
                    if (status != Godot.HttpClient.Status.Body)
                    {
                        if (status == Godot.HttpClient.Status.Connected || status == Godot.HttpClient.Status.Disconnected)
                            return Array.Empty<byte>();
                        throw new HttpSourceException($"connection lost ({status})");
                    }
                    _client.Poll();
                    byte[] chunk = _client.ReadResponseBodyChunk();
                    if (chunk.Length > 0) return chunk;
                    if (idle.Elapsed.TotalSeconds > _stall) throw new HttpSourceException($"no data for {_stall:0} s");
                    Thread.Sleep(2);
                }
            }

            public void Dispose()
            {
                _client.Close();
                _client.Dispose();
            }
        }
    }
}
