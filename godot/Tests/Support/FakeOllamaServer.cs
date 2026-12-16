using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Tests.Support
{
    /// <summary>
    /// Loopback stand-in for Ollama's /api/tags and /api/generate that records whether the client
    /// ever dropped a connection while an answer was still being written, which is what can hang
    /// the real Ollama's runner.
    /// </summary>
    public sealed class FakeOllamaServer : IDisposable
    {
        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private int _completed;
        private int _dropped;

        public int Chunks { get; set; } = 20;
        public int ChunkDelayMs { get; set; } = 10;
        public string StructuredResponse { get; set; } = "{\"answer\":\"yes\",\"confidence\":1}";

        public string Url { get; }
        public int CompletedAnswers => Volatile.Read(ref _completed);
        public int DroppedAnswers => Volatile.Read(ref _dropped);

        public FakeOllamaServer()
        {
            _listener.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
            _ = AcceptLoop();
        }

        public async Task<bool> WaitForCompleted(int count, int timeoutMs = 5000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (CompletedAnswers + DroppedAnswers < count && DateTime.UtcNow < deadline) await Task.Delay(5);
            return CompletedAnswers + DroppedAnswers >= count;
        }

        private async Task AcceptLoop()
        {
            try
            {
                while (!_stop.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                    _ = Serve(client);
                }
            }
            catch (Exception) { /* stopped */ }
        }

        private async Task Serve(TcpClient client)
        {
            using (client)
            {
                var stream = client.GetStream();
                while (!_stop.IsCancellationRequested)
                {
                    var (path, body) = await ReadRequest(stream);
                    if (path == null) return;
                    try
                    {
                        if (path.EndsWith("/api/tags")) await WriteFixed(stream, "{\"models\":[]}");
                        else if (body.Contains("\"stream\":true")) await WriteStream(client, stream);
                        else
                        {
                            await Task.Delay(Chunks * ChunkDelayMs);
                            ThrowIfPeerClosed(client);
                            await WriteFixed(stream, "{\"response\":\"" + StructuredResponse.Replace("\"", "\\\"") + "\",\"done\":true}");
                        }
                        if (!path.EndsWith("/api/tags")) Interlocked.Increment(ref _completed);
                    }
                    catch (IOException)
                    {
                        Interlocked.Increment(ref _dropped);
                        return;
                    }
                }
            }
        }

        // A write to a socket the peer closed can still succeed once; a readable socket with
        // nothing to read is the reliable sign the client hung up.
        private static void ThrowIfPeerClosed(TcpClient client)
        {
            if (client.Client.Poll(0, SelectMode.SelectRead) && client.Client.Available == 0)
                throw new IOException("client closed the connection mid-answer");
        }

        private async Task WriteStream(TcpClient client, NetworkStream stream)
        {
            await WriteAscii(stream, "HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson\r\nTransfer-Encoding: chunked\r\n\r\n");
            for (int i = 0; i <= Chunks; i++)
            {
                string line = i < Chunks
                    ? "{\"response\":\"t" + i + " \",\"done\":false}\n"
                    : "{\"response\":\"\",\"done\":true}\n";
                ThrowIfPeerClosed(client);
                await WriteAscii(stream, $"{Encoding.UTF8.GetByteCount(line):X}\r\n{line}\r\n");
                await Task.Delay(ChunkDelayMs);
            }
            await WriteAscii(stream, "0\r\n\r\n");
        }

        private static Task WriteFixed(NetworkStream stream, string json) =>
            WriteAscii(stream, $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(json)}\r\n\r\n{json}");

        private static async Task WriteAscii(NetworkStream stream, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            await stream.WriteAsync(bytes);
            await stream.FlushAsync();
        }

        private static async Task<(string path, string body)> ReadRequest(NetworkStream stream)
        {
            var head = new StringBuilder();
            var one = new byte[1];
            try
            {
                while (!head.ToString().EndsWith("\r\n\r\n"))
                {
                    if (await stream.ReadAsync(one) == 0) return (null, null);
                    head.Append((char)one[0]);
                }
            }
            catch (IOException) { return (null, null); }

            string[] lines = head.ToString().Split("\r\n");
            string path = lines[0].Split(' ')[1];
            int length = 0;
            foreach (var l in lines)
                if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    length = int.Parse(l.Substring(15).Trim());

            var body = new byte[length];
            int read = 0;
            while (read < length)
            {
                int n = await stream.ReadAsync(body.AsMemory(read));
                if (n == 0) return (null, null);
                read += n;
            }
            return (path, Encoding.UTF8.GetString(body));
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
        }
    }
}
