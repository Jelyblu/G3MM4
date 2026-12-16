using System;
using System.Threading;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// MediaPipe LLM Inference on Android through the optional G3MM4MediaPipe plugin. Kept only
    /// to compare with LiteRT-LM, as in Unity; no scene uses it. Every request opens a fresh
    /// session because the game always sends the full prompt.
    /// </summary>
    [GlobalClass]
    public partial class MediaPipeEngine : InferenceEngineBase
    {
        protected override InferenceEngineCore CreateCore()
        {
            if (!GemmaEngine.RunsOnDevice) return new UnsupportedCore();
            var client = new AndroidLlmPluginClient(AndroidRuntime.MediaPipePluginSingleton, OS.GetCacheDir());
            return new OnDeviceEngineCore(client);
        }

        /// <summary>Fails the load off-device with the same message as Unity's MediaPipeEngine.</summary>
        private sealed class UnsupportedCore : InferenceEngineCore
        {
            protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config) =>
                throw new PlatformNotSupportedException(
                    "MediaPipeEngine only runs on Android devices. Use OllamaEngine in the Editor.");

            protected override void UnloadModelNative() { }
            protected override string GenerateResponseNative(string prompt) => string.Empty;
            protected override string GenerateResponseStreamingNative(string prompt, Action<string> onToken, CancellationToken ct) => string.Empty;
            protected override void ResetSessionNative() { }
        }
    }
}
