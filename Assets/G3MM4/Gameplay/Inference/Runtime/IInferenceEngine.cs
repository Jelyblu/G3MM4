using System;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Abstraction over on-device LLM inference runtimes (LiteRT-LM, MediaPipe).
    /// All heavy operations run off the main thread so Unity's frame rate is never blocked.
    /// </summary>
    public interface IInferenceEngine : IDisposable
    {
        // ── State ──────────────────────────────────────────────────────

        /// <summary>Current model load state.</summary>
        ModelLoadState State { get; }

        /// <summary>True while a generation request is in progress.</summary>
        bool IsGenerating { get; }

        /// <summary>Descriptive error when <see cref="State"/> is <see cref="ModelLoadState.Failed"/>.</summary>
        string LastError { get; }

        // ── Lifecycle ──────────────────────────────────────────────────

        /// <summary>
        /// Loads a quantized model file (e.g. gemma3-1b-int4.task) from
        /// StreamingAssets asynchronously. On Android the file is first
        /// extracted from the APK to persistent storage.
        /// </summary>
        /// <param name="modelFileName">
        /// File name relative to StreamingAssets (e.g. "Models/gemma3-1b-int4.task").
        /// </param>
        /// <param name="config">Inference configuration.</param>
        /// <param name="progress">Optional 0-1 progress reporter for UI feedback.</param>
        /// <param name="ct">Cancellation token.</param>
        Task LoadModelAsync(
            string modelFileName,
            InferenceConfig config,
            IProgress<float> progress = null,
            CancellationToken ct = default);

        /// <summary>Unloads the model and frees native resources.</summary>
        void UnloadModel();

        // ── Inference ──────────────────────────────────────────────────

        /// <summary>
        /// Generates a complete response on a background thread.
        /// </summary>
        Task<string> GenerateResponseAsync(
            string prompt,
            CancellationToken ct = default);

        /// <summary>
        /// Streams partial tokens as they are produced.
        /// <paramref name="onToken"/> is invoked on the main thread so it
        /// can safely update UI / TextMeshPro components.
        /// <paramref name="onComplete"/> fires when the full response is ready.
        /// </summary>
        void GenerateResponseStreaming(
            string prompt,
            Action<string> onToken,
            Action<string> onComplete = null,
            Action<Exception> onError = null,
            CancellationToken ct = default);

        // ── Session ────────────────────────────────────────────────────

        /// <summary>
        /// Resets the conversation context while keeping the model loaded.
        /// Use between independent prompts to clear the KV-cache.
        /// </summary>
        void ResetSession();

        // ── Structured output ──────────────────────────────────────────

        /// <summary>
        /// Generates a response constrained to the shape of <typeparamref name="T"/>.
        /// <typeparamref name="T"/> must be a <see cref="SerializableAttribute"/>
        /// struct/class compatible with <see cref="UnityEngine.JsonUtility"/>.
        ///
        /// <paramref name="jsonSchema"/> is a JSON Schema string describing the
        /// desired output. Engines that support native structured decoding
        /// (e.g. Ollama's <c>format</c>) will use it to constrain sampling;
        /// engines that don't will embed it in the prompt and retry on parse
        /// errors. Either way, the caller always receives a valid instance
        /// of <typeparamref name="T"/> or an exception.
        /// </summary>
        Task<T> GenerateStructuredAsync<T>(
            string prompt,
            string jsonSchema,
            CancellationToken ct = default);
    }
}
