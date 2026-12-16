using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Abstract base for concrete inference engines. Handles platform-aware
    /// async model loading (via <see cref="StreamingAssetsResolver"/>),
    /// dispatches inference work to background threads, marshals streaming
    /// callbacks to the main thread, and provides a structured-output
    /// fallback (via <see cref="StructuredOutputRetryLoop"/>) for engines
    /// without native grammar-constrained decoding. Concrete implementations
    /// (LiteRT-LM, MediaPipe, Ollama, ONNX, ...) only implement the native
    /// bridge methods.
    /// </summary>
    public abstract class InferenceEngineBase : MonoBehaviour, IInferenceEngine
    {
        [Header("Model")]
        [Tooltip("File path relative to StreamingAssets (e.g. Models/gemma3-1b-int4.task)")]
        [SerializeField] private string _modelFileName = "Models/gemma3-1b-int4.task";

        [Header("Configuration")]
        [SerializeField] private InferenceConfig _config = InferenceConfig.Default;

        [Header("Auto-load")]
        [Tooltip("Load the model automatically on Start")]
        [SerializeField] private bool _loadOnStart = true;

        public ModelLoadState State { get; protected set; } = ModelLoadState.Unloaded;
        public bool IsGenerating { get; protected set; }
        public string LastError { get; protected set; }

        /// <summary>Absolute path to the model file on disk (resolved after extraction).</summary>
        protected string ResolvedModelPath { get; private set; }

        protected InferenceConfig Config => _config;

        private SynchronizationContext _unitySyncCtx;
        private CancellationTokenSource _disposeCts;
        private bool _disposed;

        // ── Unity lifecycle ────────────────────────────────────────────────

        protected virtual void Awake()
        {
            _unitySyncCtx = SynchronizationContext.Current;
            _disposeCts = new CancellationTokenSource();
        }

        protected virtual async void Start()
        {
            if (!_loadOnStart || string.IsNullOrEmpty(_modelFileName)) return;
            try
            {
                await LoadModelAsync(_modelFileName, _config, ct: _disposeCts.Token);
            }
            catch (OperationCanceledException) { /* component destroyed before load finished */ }
            catch (Exception ex)
            {
                Debug.LogError($"[InferenceEngine] Auto-load failed: {ex.Message}");
            }
        }

        protected virtual void OnDestroy()
        {
            _disposeCts?.Cancel();
            _disposeCts?.Dispose();
            UnloadModel();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            UnloadModel();
            _disposeCts?.Cancel();
            _disposeCts?.Dispose();
        }

        // ── IInferenceEngine — Loading ─────────────────────────────────────

        public async Task LoadModelAsync(
            string modelFileName,
            InferenceConfig config,
            IProgress<float> progress = null,
            CancellationToken ct = default)
        {
            if (State == ModelLoadState.Loading)
                throw new InvalidOperationException("A model is already being loaded.");

            modelFileName = PlatformModelFileName(modelFileName);
            UnloadModel();
            _config = config;
            State = ModelLoadState.Loading;
            LastError = null;

            try
            {
                progress?.Report(0f);

                string resolvedPath = modelFileName;
                if (RequiresModelFile)
                {
                    resolvedPath = await StreamingAssetsResolver.ResolveAsync(modelFileName, progress, ct);
                    ct.ThrowIfCancellationRequested();
                }

                ResolvedModelPath = resolvedPath;
                progress?.Report(0.5f);

                await Task.Run(() => LoadModelNative(resolvedPath, config), ct);
                ct.ThrowIfCancellationRequested();

                State = ModelLoadState.Ready;
                progress?.Report(1f);
                Debug.Log($"[InferenceEngine] Model loaded: {modelFileName}");
            }
            catch (OperationCanceledException)
            {
                State = ModelLoadState.Unloaded;
                throw;
            }
            catch (Exception ex)
            {
                State = ModelLoadState.Failed;
                LastError = ex.Message;
                Debug.LogError($"[InferenceEngine] Load failed: {ex}");
                throw;
            }
        }

        public void UnloadModel()
        {
            if (State == ModelLoadState.Unloaded) return;

            try { UnloadModelNative(); }
            catch (Exception ex) { Debug.LogWarning($"[InferenceEngine] Unload warning: {ex.Message}"); }

            State = ModelLoadState.Unloaded;
            IsGenerating = false;
            ResolvedModelPath = null;
        }

        // ── IInferenceEngine — Generation ──────────────────────────────────

        public async Task<string> GenerateResponseAsync(string prompt, CancellationToken ct = default)
        {
            EnsureReady();
            IsGenerating = true;
            try { return await Task.Run(() => GenerateResponseNative(prompt), ct); }
            finally { IsGenerating = false; }
        }

        public void GenerateResponseStreaming(
            string prompt,
            Action<string> onToken,
            Action<string> onComplete = null,
            Action<Exception> onError = null,
            CancellationToken ct = default)
        {
            EnsureReady();
            IsGenerating = true;
            StreamingCallbackCoordinator.Run(
                _unitySyncCtx,
                (tokenPoster, token) => GenerateResponseStreamingNative(prompt, tokenPoster, token),
                onToken, onComplete, onError,
                generating => IsGenerating = generating,
                ct);
        }

        public void ResetSession()
        {
            EnsureReady();
            ResetSessionNative();
        }

        /// <summary>
        /// Default structured output implementation: prompt-augment + parse
        /// + retry. Engines with native grammar-constrained decoding
        /// (Ollama's <c>format:schema</c>) should override this.
        /// </summary>
        public virtual Task<T> GenerateStructuredAsync<T>(
            string prompt, string jsonSchema, CancellationToken ct = default) =>
            GenerateStructuredByPromptAsync<T>(prompt, jsonSchema, ct);

        /// <summary>
        /// The prompt + parse + retry path, callable from engines whose parent
        /// overrides <see cref="GenerateStructuredAsync{T}"/> (e.g. GemmaEngine on Android).
        /// </summary>
        protected Task<T> GenerateStructuredByPromptAsync<T>(
            string prompt, string jsonSchema, CancellationToken ct)
        {
            EnsureReady();
            return StructuredOutputRetryLoop.RunAsync<T>(
                prompt, jsonSchema,
                (p, c) => Task.Run(() => GenerateResponseNative(p), c),
                generating => IsGenerating = generating,
                ct);
        }

        // ── Native bridge (concrete engines implement) ─────────────────────

        /// <summary>Initialise the native runtime with the model file. Called on a background thread.</summary>
        protected abstract void LoadModelNative(string absoluteModelPath, InferenceConfig config);

        /// <summary>Release all native resources.</summary>
        protected abstract void UnloadModelNative();

        /// <summary>Blocking full-response generation. Called on a background thread.</summary>
        protected abstract string GenerateResponseNative(string prompt);

        /// <summary>
        /// Blocking streaming generation. Invoke <paramref name="onToken"/> for each
        /// partial token. Return the complete concatenated response. Called on a
        /// background thread; <paramref name="onToken"/> is already marshalled to
        /// the main thread by the base class.
        /// </summary>
        protected abstract string GenerateResponseStreamingNative(
            string prompt, Action<string> onToken, CancellationToken ct);

        /// <summary>Clear conversation / KV-cache state in the native runtime.</summary>
        protected abstract void ResetSessionNative();

        /// <summary>
        /// Override to false in engines that don't need a real model file
        /// because they connect to an external model runtime (e.g. OllamaEngine).
        /// </summary>
        protected virtual bool RequiresModelFile => true;

        /// <summary>
        /// Lets an engine load a different file per platform (GemmaEngine loads
        /// a .litertlm on Android while the scene keeps its Editor settings).
        /// </summary>
        protected virtual string PlatformModelFileName(string configured) => configured;

        // ── Common guardrail ────────────────────────────────────────────────

        protected void EnsureReady()
        {
            if (State != ModelLoadState.Ready)
                throw new InvalidOperationException(
                    $"Engine is not ready (state: {State}). Load a model first.");
            if (IsGenerating)
                throw new InvalidOperationException(
                    "A generation request is already in progress.");
        }
    }
}
