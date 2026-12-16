using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// Inference engine that talks to a local Ollama server over HTTP. Used on desktop and in
    /// the Godot editor to run the real Gemma model; on Android <c>GemmaEngine</c> swaps to
    /// LiteRT-LM on the device instead.
    ///
    /// Requirements:
    ///   1. Ollama running locally (default: http://localhost:11434).
    ///   2. The target model already pulled (e.g. `ollama pull gemma4:e2b`).
    ///
    /// JSON building, string extraction, and error classification are
    /// delegated to <see cref="OllamaJson"/>, <see cref="OllamaRequestBuilder"/>,
    /// and <see cref="OllamaErrors"/> respectively.
    /// </summary>
    public class OllamaEngineCore : InferenceEngineCore
    {
        /// <summary>Base URL of the local Ollama server.</summary>
        public string OllamaUrl { get; set; } = "http://localhost:11434";

        /// <summary>Model tag as shown by `ollama list` (e.g. gemma4:e2b).</summary>
        public string OllamaModel { get; set; } = "gemma4:e2b";

        /// <summary>Request timeout in seconds (generation can be slow on CPU).</summary>
        public int TimeoutSeconds { get; set; } = 120;

        // Ollama is stateless per HTTP call — we don't need a model file.
        protected override bool RequiresModelFile => false;

        private HttpClient _http;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(TimeoutSeconds) };

            // Fail fast if Ollama isn't running.
            try
            {
                var resp = _http.GetAsync($"{OllamaUrl}/api/tags").GetAwaiter().GetResult();
                OllamaErrors.ThrowIfError(resp, "/api/tags");
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Cannot reach Ollama at {OllamaUrl}. Is it running? ({ex.Message})", ex);
            }
        }

        protected override void UnloadModelNative()
        {
            _http?.Dispose();
            _http = null;
        }

        protected override string GenerateResponseNative(string prompt)
        {
            string body = OllamaRequestBuilder.BuildGenerate(OllamaModel, prompt, stream: false, Config);
            using var content = new StringContent(body, Encoding.UTF8, "application/json");

            var resp = _http.PostAsync($"{OllamaUrl}/api/generate", content).GetAwaiter().GetResult();
            OllamaErrors.ThrowIfError(resp, "/api/generate");

            string json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return OllamaJson.ExtractField(json, "response");
        }

        protected override string GenerateResponseStreamingNative(
            string prompt, Action<string> onToken, CancellationToken ct)
        {
            string body = OllamaRequestBuilder.BuildGenerate(OllamaModel, prompt, stream: true, Config);
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{OllamaUrl}/api/generate")
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };

            using var resp = _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
                                  .GetAwaiter().GetResult();
            OllamaErrors.ThrowIfError(resp, "/api/generate");

            var full = new StringBuilder();
            var stream = resp.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
            // Register a cancellation callback that disposes the stream so
            // a blocking ReadLine() or EndOfStream peek parked mid-token
            // unblocks immediately when the caller cancels. Without this,
            // cancellation was only observed between tokens — if Ollama
            // stalled we waited up to the HttpClient Timeout (default 120s).
            using var cancelRegistration = ct.Register(() =>
            {
                try { stream.Dispose(); }
                catch (ObjectDisposedException) { /* already disposed on the reader path */ }
                catch (Exception) { /* nothing we can do from the callback */ }
            });
            try
            {
                using var reader = new StreamReader(stream, Encoding.UTF8);

                // Ollama streams newline-delimited JSON: one object per token.
                // Both reader.EndOfStream and reader.ReadLine are blocking
                // sync operations on the NetworkStream — the disposal in the
                // cancellation callback surfaces there as IOException /
                // ObjectDisposedException, which we translate to a clean
                // cancellation exit.
                while (!ct.IsCancellationRequested)
                {
                    bool atEnd;
                    try { atEnd = reader.EndOfStream; }
                    catch (IOException)           when (ct.IsCancellationRequested) { break; }
                    catch (ObjectDisposedException) when (ct.IsCancellationRequested) { break; }
                    if (atEnd) break;

                    string line;
                    try { line = reader.ReadLine(); }
                    catch (IOException)           when (ct.IsCancellationRequested) { break; }
                    catch (ObjectDisposedException) when (ct.IsCancellationRequested) { break; }

                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string token = OllamaJson.ExtractField(line, "response");
                    if (!string.IsNullOrEmpty(token))
                    {
                        full.Append(token);
                        onToken?.Invoke(token);
                    }
                    if (line.Contains("\"done\":true")) break;
                }
                // Propagate cancellation as OperationCanceledException so
                // StreamingCallbackCoordinator's OCE branch runs (silent
                // flag reset) instead of the general error path.
                ct.ThrowIfCancellationRequested();
                return full.ToString();
            }
            finally
            {
                try { stream.Dispose(); } catch (ObjectDisposedException) { }
            }
        }

        protected override void ResetSessionNative()
        {
            // Ollama /api/generate is stateless — nothing to reset without a
            // conversation `context` payload.
        }

        /// <summary>
        /// Uses Ollama's native <c>format</c> field to request JSON matching
        /// <paramref name="jsonSchema"/>. Ollama applies grammar-constrained
        /// decoding server-side when the model supports it. Some models fail
        /// to load the vocabulary required for <c>format</c>; in that case
        /// this falls back to the base prompt-and-retry parser.
        /// </summary>
        public override async Task<T> GenerateStructuredAsync<T>(
            string prompt, string jsonSchema, CancellationToken ct = default)
        {
            EnsureReady();
            IsGenerating = true;
            try
            {
                string body = OllamaRequestBuilder.BuildStructured(OllamaModel, prompt, jsonSchema, Config);
                using var content = new StringContent(body, Encoding.UTF8, "application/json");

                var resp = await _http.PostAsync($"{OllamaUrl}/api/generate", content, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    string errorBody = resp.Content != null ? await resp.Content.ReadAsStringAsync() : "";

                    if (OllamaErrors.ShouldFallbackFromStructuredFormatError(errorBody))
                    {
                        InferenceLog.Warn(
                            "[OllamaEngine] Ollama rejected native structured format for this model. " +
                            "Falling back to prompt-based JSON parsing.");
                        IsGenerating = false;
                        return await base.GenerateStructuredAsync<T>(prompt, jsonSchema, ct);
                    }

                    throw OllamaErrors.Build(resp, "/api/generate", errorBody);
                }

                string fullJson = await resp.Content.ReadAsStringAsync();
                string modelOutput = OllamaJson.ExtractField(fullJson, "response");

                if (string.IsNullOrWhiteSpace(modelOutput))
                    throw new FormatException("Ollama returned an empty response.");

                return LenientJson.FromJson<T>(modelOutput);
            }
            finally { IsGenerating = false; }
        }
    }
}
