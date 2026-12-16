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

        /// <summary>Per-request timeout in seconds (generation can be slow on CPU).</summary>
        public int TimeoutSeconds { get; set; } = 120;

        // Ollama is stateless per HTTP call — we don't need a model file.
        protected override bool RequiresModelFile => false;

        // A cancel releases the engine at once; the abandoned answer is read to its end
        // (OllamaHttp explains why the connection is never dropped).
        protected override bool ReleaseOnCancel => true;

        private static HttpClient Http => OllamaHttp.Client;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config)
        {
            // Fail fast if Ollama isn't running.
            try
            {
                using var timeout = OllamaHttp.TimeoutAfter(TimeoutSeconds);
                using var resp = Http.GetAsync($"{OllamaUrl}/api/tags", timeout.Token).GetAwaiter().GetResult();
                OllamaErrors.ThrowIfError(resp, "/api/tags");
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Cannot reach Ollama at {OllamaUrl}. Is it running? ({ex.Message})", ex);
            }
        }

        // The shared client stays open: abandoned answers still in flight must finish reading.
        protected override void UnloadModelNative() { }

        protected override string GenerateResponseNative(string prompt)
        {
            string body = OllamaRequestBuilder.BuildGenerate(OllamaModel, prompt, stream: false, Config);
            var (resp, json) = PostGenerateAsync(body).GetAwaiter().GetResult();
            using (resp)
            {
                if (!resp.IsSuccessStatusCode) throw OllamaErrors.Build(resp, "/api/generate", json);
                return OllamaJson.ExtractField(json, "response");
            }
        }

        protected override string GenerateResponseStreamingNative(
            string prompt, Action<string> onToken, CancellationToken ct)
        {
            // Cancelled before anything went out: nothing to abandon.
            ct.ThrowIfCancellationRequested();

            string body = OllamaRequestBuilder.BuildGenerate(OllamaModel, prompt, stream: true, Config);
            using var timeout = OllamaHttp.TimeoutAfter(TimeoutSeconds);
            try
            {
                // ct is deliberately not passed to the HTTP calls: a cancel stops the tokens, and
                // the rest of the answer is read and discarded by OllamaStreamReader.
                using var req = new HttpRequestMessage(HttpMethod.Post, $"{OllamaUrl}/api/generate")
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };
                using var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                                     .GetAwaiter().GetResult();
                OllamaErrors.ThrowIfError(resp, "/api/generate");

                using var stream = resp.Content.ReadAsStream(timeout.Token);
                // A blocking ReadLine() does not observe tokens; disposing the stream is the only
                // way to stop waiting on an Ollama that stopped writing.
                using var stall = timeout.Token.Register(() =>
                {
                    try { stream.Dispose(); } catch (Exception) { /* nothing to do from the callback */ }
                });
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return OllamaStreamReader.ReadAll(reader, onToken, ct);
            }
            catch (Exception ex) when (timeout.IsCancellationRequested &&
                                       ex is OperationCanceledException or IOException or ObjectDisposedException)
            {
                throw OllamaHttp.TimedOut("/api/generate", TimeoutSeconds, OllamaModel);
            }
        }

        /// <summary>POSTs to /api/generate and reads the whole body, with the per-request timeout.</summary>
        private async Task<(HttpResponseMessage resp, string body)> PostGenerateAsync(string body)
        {
            using var timeout = OllamaHttp.TimeoutAfter(TimeoutSeconds);
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            try
            {
                var resp = await Http.PostAsync($"{OllamaUrl}/api/generate", content, timeout.Token)
                                     .ConfigureAwait(false);
                string text = resp.Content != null
                    ? await resp.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false)
                    : "";
                return (resp, text);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                throw OllamaHttp.TimedOut("/api/generate", TimeoutSeconds, OllamaModel);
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
                ct.ThrowIfCancellationRequested();
                string body = OllamaRequestBuilder.BuildStructured(OllamaModel, prompt, jsonSchema, Config);

                // A cancel releases the caller at once and abandons the request instead of
                // dropping its connection (see OllamaHttp).
                var (resp, text) = await OllamaHttp.AwaitOrAbandon(PostGenerateAsync(body), ct);
                using (resp)
                {
                    if (!resp.IsSuccessStatusCode)
                    {
                        if (OllamaErrors.ShouldFallbackFromStructuredFormatError(text))
                        {
                            InferenceLog.Warn(
                                "[OllamaEngine] Ollama rejected native structured format for this model. " +
                                "Falling back to prompt-based JSON parsing.");
                            IsGenerating = false;
                            return await base.GenerateStructuredAsync<T>(prompt, jsonSchema, ct);
                        }

                        throw OllamaErrors.Build(resp, "/api/generate", text);
                    }
                }

                string modelOutput = OllamaJson.ExtractField(text, "response");

                if (string.IsNullOrWhiteSpace(modelOutput))
                    throw new FormatException("Ollama returned an empty response.");

                return LenientJson.FromJson<T>(modelOutput);
            }
            finally { IsGenerating = false; }
        }
    }
}
