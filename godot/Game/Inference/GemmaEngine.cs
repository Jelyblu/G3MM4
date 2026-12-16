using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// The engine the game scenes use. On desktop and in the editor it is the Ollama engine it
    /// inherits from; on an Android device it runs Gemma 4 E2B on the phone with LiteRT-LM through
    /// the G3MM4LiteRtLm plugin. Inheriting keeps every scene's Ollama settings, as in Unity.
    /// </summary>
    [GlobalClass]
    public partial class GemmaEngine : OllamaEngine
    {
        public const string DefaultAndroidModel = "Models/gemma-4-E2B-it.litertlm";

        private string _androidModelFileName = DefaultAndroidModel;

        /// <summary>Path relative to res://, or already copied to user:// on the phone. Read at each load.</summary>
        [ExportGroup("Android (LiteRT-LM)")]
        [Export]
        public string AndroidModelFileName
        {
            get => _androidModelFileName;
            set { _androidModelFileName = value; if (Core is OnDeviceEngineCore c) c.PlatformModelFile = value; }
        }

        public static bool RunsOnDevice => OS.HasFeature("android");

        protected override InferenceEngineCore CreateCore()
        {
            if (!RunsOnDevice) return CreateOllamaCore();
            var client = new AndroidLlmPluginClient(AndroidRuntime.LiteRtPluginSingleton, OS.GetCacheDir());
            return new OnDeviceEngineCore(client, AndroidModelFileName);
        }
    }
}
