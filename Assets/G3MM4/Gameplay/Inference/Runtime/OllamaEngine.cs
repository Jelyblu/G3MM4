using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Inference engine that talks to a local Ollama server over HTTP.
    /// Use this in the Unity Editor to prototype against the real Gemma model
    /// without building to an Android device. In production Android builds
    /// the MediaPipeEngine (on-device) is used instead.
    ///
    /// Requirements:
    ///   1. Ollama running locally (default: http://localhost:11434).
    ///   2. The target model already pulled (e.g. `ollama pull gemma4:e2b`).
    ///
    /// JSON building, string extraction, and error classification are
    /// delegated to <see cref="OllamaJson"/>, <see cref="OllamaRequestBuilder"/>,
    /// and <see cref="OllamaErrors"/> respectively.
    /// </summary>
    public class OllamaEngine : InferenceEngineBase
    {
        [Header("Ollama Settings")]
        [Tooltip("Base URL of the local Ollama server.")]
        [SerializeField] private string _ollamaUrl = "http://localhost:11434";

        [Tooltip("Model tag as shown by `ollama list` (e.g. gemma4:e2b).")]
        [SerializeField] private string _ollamaModel = "gemma4:e2b";

        [Tooltip("Request timeout in seconds (generation can be slow on CPU).")]
        [SerializeField] private int _timeoutSeconds = 120;

        // Ollama is stateless per HTTP call — we don't need a model file.
        protected override bool RequiresModelFile => false;

        private HttpClient _http;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(_timeoutSeconds) };

            // Fail fast if Ollama isn't running.
            try
            {
                var resp = _http.GetAsync($"{_ollamaUrl}/api/tags").GetAwaiter().GetResult();
                OllamaErrors.ThrowIfError(resp, "/api/tags");
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Cannot reach Ollama at {_ollamaUrl}. Is it running? ({ex.Message})", ex);
            }

            Debug.Log($"[OllamaEngine] Connected to {_ollamaUrl}, using model '{_ollamaModel}'.");
        }

        protected override void UnloadModelNative()
        {
            _http?.Dispose();
            _http = null;
        }

        protected override string GenerateResponseNative(string prompt)
        {
            string body = OllamaRequestBuilder.BuildGenerate(_ollamaModel, prompt, stream: false, Config);
            using var content = new StringContent(body, Encoding.UTF8, "application/json");

            var resp = _http.PostAsync($"{_ollamaUrl}/api/generate", content).GetAwaiter().GetResult();
            OllamaErrors.ThrowIfError(resp, "/api/generate");

            string json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return OllamaJson.ExtractField(json, "response");
        }

        protected override string GenerateResponseStreamingNative(
            string prompt, Action<string> onToken, CancellationToken ct)
        {
            string body = OllamaRequestBuilder.BuildGenerate(_ollamaModel, prompt, stream: true, Config);
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{_ollamaUrl}/api/generate")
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
                string body = OllamaRequestBuilder.BuildStructured(_ollamaModel, prompt, jsonSchema, Config);
                using var content = new StringContent(body, Encoding.UTF8, "application/json");

                var resp = await _http.PostAsync($"{_ollamaUrl}/api/generate", content, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    string errorBody = resp.Content != null ? await resp.Content.ReadAsStringAsync() : "";

                    if (OllamaErrors.ShouldFallbackFromStructuredFormatError(errorBody))
                    {
                        Debug.LogWarning(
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

                return JsonUtility.FromJson<T>(modelOutput);
            }
            finally { IsGenerating = false; }
        }
    }
}
