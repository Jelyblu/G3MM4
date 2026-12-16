using System;
using System.IO;
using System.Text;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>
    /// Reads Ollama's newline-delimited JSON stream (one object per token) to its very end.
    /// After <paramref name="ct"/> is cancelled the remaining lines are read and discarded instead
    /// of dropping the connection, which can hang Ollama's runner (see <see cref="OllamaHttp"/>).
    /// Lines after <c>"done":true</c> are read too, so the response is fully consumed and the
    /// connection goes back to the pool rather than being closed under Ollama.
    /// </summary>
    public static class OllamaStreamReader
    {
        public static string ReadAll(TextReader reader, Action<string> onToken, CancellationToken ct)
        {
            var full = new StringBuilder();
            bool done = false;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (done || ct.IsCancellationRequested || string.IsNullOrWhiteSpace(line)) continue;

                string token = OllamaJson.ExtractField(line, "response");
                if (!string.IsNullOrEmpty(token))
                {
                    full.Append(token);
                    onToken?.Invoke(token);
                }
                if (line.Contains("\"done\":true")) done = true;
            }
            // Cancellation surfaces as OperationCanceledException so the coordinator's silent
            // branch runs instead of the error path.
            ct.ThrowIfCancellationRequested();
            return full.ToString();
        }
    }
}
