using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Node face of an inference engine: the Godot port of Unity's <c>InferenceEngineBase</c>
    /// component. Holds the designer settings, owns an engine-free <see cref="InferenceEngineCore"/>
    /// and forwards <see cref="IInferenceEngine"/> to it. Consumers reach it through an exported
    /// reference, an ancestor, or <see cref="Active"/> (see "Inference access" in PORTING.md).
    /// </summary>
    public abstract partial class InferenceEngineBase : Node, IInferenceEngine
    {
        // Engines in the tree, oldest first. Unity's FindFirstObjectByType returned any remaining
        // engine, so when the newest one leaves, the previous one becomes Active again.
        private static readonly List<InferenceEngineBase> InTree = new List<InferenceEngineBase>();

        private CancellationTokenSource _exitCts;

        /// <summary>The engine in the tree that entered it most recently; replaces FindFirstObjectByType.</summary>
        public static InferenceEngineBase Active
        {
            get
            {
                for (int i = InTree.Count - 1; i >= 0; i--)
                {
                    if (IsInstanceValid(InTree[i])) return InTree[i];
                    InTree.RemoveAt(i);
                }
                return null;
            }
        }

        /// <summary>Path relative to res:// or user:// (e.g. Models/gemma3-1b-int4.task).</summary>
        [ExportGroup("Model")]
        [Export] public string ModelFileName { get; set; } = "Models/gemma3-1b-int4.task";

        [ExportGroup("Configuration")]
        [Export] public int MaxTokens { get; set; } = 2048;
        [Export] public float Temperature { get; set; } = 0.8f;
        [Export] public int TopK { get; set; } = 40;
        [Export] public int RandomSeed { get; set; }
        [Export] public AccelerationBackend Backend { get; set; } = AccelerationBackend.Auto;

        /// <summary>Load the model automatically when the node is ready.</summary>
        [ExportGroup("Auto-load")]
        [Export] public bool LoadOnStart { get; set; } = true;

        protected InferenceEngineCore Core { get; private set; }

        /// <summary>The settings the next load uses; after a load, the settings it used.</summary>
        public InferenceConfig Config => Core?.Config ?? ExportedConfig();

        public ModelLoadState State => Core?.State ?? ModelLoadState.Unloaded;
        public bool IsGenerating => Core?.IsGenerating ?? false;
        public string LastError => Core?.LastError;

        /// <summary>Builds the engine-free engine from the exported settings. Called once, on entering the tree.</summary>
        protected abstract InferenceEngineCore CreateCore();

        /// <summary>
        /// True when the core belongs to someone else (the on-device model shared by every scene):
        /// this node then neither configures nor releases it.
        /// </summary>
        protected virtual bool CoreIsShared => false;

        public override void _EnterTree()
        {
            InferenceLog.Warning = GD.PushWarning;
            InferenceLog.Error = GD.PushError;
            _exitCts ??= new CancellationTokenSource();
            if (Core == null)
            {
                Core = CreateCore();
                if (!CoreIsShared)
                {
                    Core.Config = ExportedConfig();
                    Core.ModelPathResolver = ModelPathResolver.ResolveAsync;
                }
            }
            if (!CoreIsShared) Core.MainThreadContext = SynchronizationContext.Current;
            InTree.Remove(this);
            InTree.Add(this);
        }

        public override async void _Ready()
        {
            if (!LoadOnStart || string.IsNullOrEmpty(ModelFileName)) return;
            try
            {
                await LoadModelAsync(ModelFileName, ExportedConfig(), ct: _exitCts.Token);
            }
            catch (OperationCanceledException) { /* node freed before the load finished */ }
            catch (Exception ex)
            {
                GD.PushError($"[InferenceEngine] Auto-load failed: {ex.Message}");
            }
        }

        public override void _ExitTree()
        {
            InTree.Remove(this);
        }

        // Unity unloaded in OnDestroy, not on disable: reparenting the engine across a scene
        // change (exit + enter tree) must keep the model loaded.
        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            _exitCts?.Cancel();
            _exitCts?.Dispose();
            _exitCts = null;
            if (!CoreIsShared) Core?.UnloadModel();
        }

        /// <summary>
        /// <see cref="IInferenceEngine"/>'s Dispose, as in Unity: cancels the auto-load and unloads the
        /// model, but leaves the node usable. Without this the interface would map to
        /// GodotObject.Dispose and release the managed wrapper of a node still in the tree.
        /// </summary>
        void IDisposable.Dispose()
        {
            _exitCts?.Cancel();
            UnloadModel();
        }

        // When Godot does release the wrapper, the native model must go with it.
        protected override void Dispose(bool disposing)
        {
            if (disposing && !CoreIsShared) Core?.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>
        /// The engine a consumer should use: its exported reference if set, else the nearest
        /// ancestor engine, else <see cref="Active"/>. Mirrors Unity's GetComponent →
        /// GetComponentInParent → FindFirstObjectByType chain.
        /// </summary>
        public static InferenceEngineBase Find(Node from, InferenceEngineBase exported = null)
        {
            if (exported != null && IsInstanceValid(exported)) return exported;
            for (Node n = from; n != null; n = n.GetParent())
                if (n is InferenceEngineBase engine) return engine;
            return Active != null && IsInstanceValid(Active) ? Active : null;
        }

        public virtual Task LoadModelAsync(string modelFileName, InferenceConfig config,
            IProgress<float> progress = null, CancellationToken ct = default) =>
            Core.LoadModelAsync(modelFileName, config, progress, ct);

        public virtual void UnloadModel() => Core?.UnloadModel();

        public Task<string> GenerateResponseAsync(string prompt, CancellationToken ct = default) =>
            Core.GenerateResponseAsync(prompt, ct);

        public void GenerateResponseStreaming(string prompt, Action<string> onToken,
            Action<string> onComplete = null, Action<Exception> onError = null, CancellationToken ct = default) =>
            Core.GenerateResponseStreaming(prompt, onToken, onComplete, onError, ct);

        public void ResetSession() => Core.ResetSession();

        public Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct = default) =>
            Core.GenerateStructuredAsync<T>(prompt, jsonSchema, ct);

        private InferenceConfig ExportedConfig() => new InferenceConfig
        {
            MaxTokens = MaxTokens,
            Temperature = Temperature,
            TopK = TopK,
            RandomSeed = RandomSeed,
            Backend = Backend
        };
    }
}
