using System;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// Abstraction over LLM inference runtimes (Ollama, LiteRT-LM, MediaPipe, Stub).
    /// All heavy operations run off the main thread so the frame rate is never blocked.
    /// </summary>
    public interface IInferenceEngine : IDisposable
    {
        /// <summary>Current model load state.</summary>
        ModelLoadState State { get; }

        /// <summary>True while a generation request is in progress.</summary>
        bool IsGenerating { get; }

        /// <summary>Descriptive error when <see cref="State"/> is <see cref="ModelLoadState.Failed"/>.</summary>
        string LastError { get; }

        /// <summary>
        /// Loads a model file asynchronously. <paramref name="modelFileName"/> is relative to the
        /// bundled models (res://) or the user's model folder (user://); on Android a bundled file
        /// is first copied to user:// so the native runtime can open it.
        /// </summary>
        Task LoadModelAsync(
            string modelFileName,
            InferenceConfig config,
            IProgress<float> progress = null,
            CancellationToken ct = default);

        /// <summary>Unloads the model and frees native resources.</summary>
        void UnloadModel();

        /// <summary>Generates a complete response on a background thread.</summary>
        Task<string> GenerateResponseAsync(string prompt, CancellationToken ct = default);

        /// <summary>
        /// Streams partial tokens as they are produced. Every callback is invoked on the
        /// main thread, so it can update UI nodes directly.
        /// </summary>
        void GenerateResponseStreaming(
            string prompt,
            Action<string> onToken,
            Action<string> onComplete = null,
            Action<Exception> onError = null,
            CancellationToken ct = default);

        /// <summary>Resets the conversation context while keeping the model loaded.</summary>
        void ResetSession();

        /// <summary>
        /// Generates a response constrained to the shape of <typeparamref name="T"/>, parsed with
        /// <see cref="LenientJson"/>. Engines with native structured decoding (Ollama's
        /// <c>format</c>) constrain sampling with <paramref name="jsonSchema"/>; the others embed
        /// it in the prompt and retry on parse errors. The caller gets an instance or an exception.
        /// </summary>
        Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct = default);
    }
}
