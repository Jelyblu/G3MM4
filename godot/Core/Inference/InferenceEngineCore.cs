using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// Engine-free port of Unity's <c>InferenceEngineBase</c>: model loading, background
    /// dispatch, main-thread marshalling of streaming callbacks and the prompt + parse + retry
    /// structured-output fallback. Concrete engines only implement the native bridge. The Godot
    /// node <c>G3MM4.Game.Inference.InferenceEngineBase</c> owns one of these and forwards to it.
    /// </summary>
    public abstract partial class InferenceEngineCore : IInferenceEngine
    {
        private InferenceConfig _config = InferenceConfig.Default;
        private bool _disposed;

        protected InferenceEngineCore()
        {
            MainThreadContext = SynchronizationContext.Current;
        }

        public ModelLoadState State { get; protected set; } = ModelLoadState.Unloaded;
        public bool IsGenerating { get; protected set; }
        public string LastError { get; protected set; }

        /// <summary>Context streaming callbacks are posted to. Captured at construction.</summary>
        public SynchronizationContext MainThreadContext { get; set; }

        /// <summary>
        /// Turns the configured relative model path into a file the native runtime can open.
        /// The game installs the res:// / user:// resolver; the default only accepts existing paths.
        /// </summary>
        public Func<string, IProgress<float>, CancellationToken, Task<string>> ModelPathResolver { get; set; } = ResolveExistingFile;

        /// <summary>Absolute path to the model file on disk (resolved after extraction).</summary>
        protected string ResolvedModelPath { get; private set; }

        /// <summary>
        /// A load failure is a warning without stack trace: for an owner that handles failures
        /// itself (the on-device model falls back GPU → CPU and shows the reason on screen).
        /// </summary>
        public bool QuietLoadFailures { get; set; }

        public InferenceConfig Config
        {
            get => _config;
            set => _config = value;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            UnloadModel();
        }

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
                    resolvedPath = await ModelPathResolver(modelFileName, progress, ct);
                    ct.ThrowIfCancellationRequested();
                }

                ResolvedModelPath = resolvedPath;
                progress?.Report(0.5f);

                await Task.Run(() => LoadModelNative(resolvedPath, config), ct);
                ct.ThrowIfCancellationRequested();

                State = ModelLoadState.Ready;
                progress?.Report(1f);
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
                if (QuietLoadFailures) InferenceLog.Warn($"[InferenceEngine] Load failed: {ex.GetType().Name}: {ex.Message}");
                else InferenceLog.Fail($"[InferenceEngine] Load failed: {ex}");
                throw;
            }
        }

        public void UnloadModel()
        {
            if (State == ModelLoadState.Unloaded) return;

            try { UnloadModelNative(); }
            catch (Exception ex) { InferenceLog.Warn($"[InferenceEngine] Unload warning: {ex.Message}"); }

            State = ModelLoadState.Unloaded;
            IsGenerating = false;
            ResolvedModelPath = null;
        }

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
                MainThreadContext,
                (tokenPoster, token) => GenerateResponseStreamingNative(prompt, tokenPoster, token),
                onToken, onComplete, onError,
                generating => IsGenerating = generating,
                ct,
                ReleaseOnCancel);
        }

        public void ResetSession()
        {
            EnsureReady();
            ResetSessionNative();
        }

        /// <summary>
        /// Default structured output: prompt-augment + parse + retry. Engines with native
        /// grammar-constrained decoding (Ollama's <c>format:schema</c>) override this.
        /// </summary>
        public virtual Task<T> GenerateStructuredAsync<T>(
            string prompt, string jsonSchema, CancellationToken ct = default) =>
            GenerateStructuredByPromptAsync<T>(prompt, jsonSchema, ct);

        /// <summary>The prompt + parse + retry path, for engines whose parent overrides it.</summary>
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

        protected void EnsureReady()
        {
            if (State != ModelLoadState.Ready)
                throw new InvalidOperationException(
                    $"Engine is not ready (state: {State}). Load a model first.");
            if (IsGenerating)
                throw new InvalidOperationException(
                    "A generation request is already in progress.");
        }

        private static Task<string> ResolveExistingFile(string path, IProgress<float> progress, CancellationToken ct)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Model file not found: {path}", path);
            progress?.Report(0.4f);
            return Task.FromResult(Path.GetFullPath(path));
        }
    }
}
