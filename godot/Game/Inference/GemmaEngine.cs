using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// The engine the game scenes use. On desktop and in the editor it is the Ollama engine it
    /// inherits from; on an Android device it runs Gemma 4 E2B on the phone with LiteRT-LM. There
    /// every GemmaEngine shares the one model the <see cref="OnDeviceModel"/> autoload loads at game
    /// start: this node neither loads nor unloads it, so a scene change keeps it loaded.
    /// Inheriting keeps every scene's Ollama settings, as in Unity.
    /// </summary>
    [GlobalClass]
    public partial class GemmaEngine : OllamaEngine
    {
        public const string DefaultAndroidModel = "Models/gemma-4-E2B-it.litertlm";

        private OnDeviceModel _host;

        /// <summary>True on the phone (or a diagnostics run simulating it).</summary>
        public static bool RunsOnDevice => OnDeviceModel.RunsOnDevice;

        protected override bool CoreIsShared => _host != null;

        public bool UsesCore(InferenceEngineCore core) => core != null && Core == core;

        protected override InferenceEngineCore CreateCore()
        {
            if (!RunsOnDevice) return CreateOllamaCore();
            _host = OnDeviceModel.Resolve(this);
            if (_host != null) return _host.SharedCore();
            // A scene run without the autoload: load a model of its own, as before the shared model.
            GD.PushWarning("[GemmaEngine] No OnDeviceModel autoload: this engine loads its own on-device model.");
            var client = new AndroidLlmPluginClient(AndroidRuntime.LiteRtPluginSingleton, OS.GetCacheDir());
            return new OnDeviceEngineCore(client, DefaultAndroidModel);
        }

        /// <summary>On the phone: asks the shared model to load (once) instead of loading a model of its own.</summary>
        public override Task LoadModelAsync(string modelFileName, InferenceConfig config,
            IProgress<float> progress = null, CancellationToken ct = default)
        {
            if (!CoreIsShared) return base.LoadModelAsync(modelFileName, config, progress, ct);
            _host.Preload();
            return Task.CompletedTask;
        }

        /// <summary>On the phone the model belongs to <see cref="OnDeviceModel"/>; a scene cannot unload it.</summary>
        public override void UnloadModel()
        {
            if (!CoreIsShared) base.UnloadModel();
        }
    }
}
