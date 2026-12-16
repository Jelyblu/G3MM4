using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// The engine the game scenes use. In the Editor (and desktop) it is the
    /// Ollama engine it inherits from; on an Android device it runs Gemma 4
    /// E2B on the phone with LiteRT-LM. Inheriting keeps every scene's Ollama
    /// settings and every <c>is OllamaEngine</c> check working, and gameplay
    /// code keeps finding an <see cref="InferenceEngineBase"/> as before.
    /// </summary>
    public class GemmaEngine : OllamaEngine
    {
        public const string DefaultAndroidModel = "Models/gemma-4-E2B-it.litertlm";

        [Header("Android (LiteRT-LM)")]
        [Tooltip("Path relative to StreamingAssets, or already copied to persistentDataPath on the phone.")]
        [SerializeField] private string _androidModelFileName = DefaultAndroidModel;

        public string AndroidModelFileName => _androidModelFileName;

#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly LiteRtLmClient _client = new LiteRtLmClient();
        private string _cacheDir;

        protected override void Awake()
        {
            base.Awake();
            // Application.* is main-thread only; the load runs on a worker thread.
            _cacheDir = Application.temporaryCachePath;
        }

        protected override bool RequiresModelFile => true;

        protected override string PlatformModelFileName(string configured) => _androidModelFileName;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config) =>
            _client.Load(absoluteModelPath, config, _cacheDir);

        protected override void UnloadModelNative() => _client.Dispose();

        protected override string GenerateResponseNative(string prompt) => _client.Generate(prompt, Config);

        protected override string GenerateResponseStreamingNative(string prompt, Action<string> onToken, CancellationToken ct) =>
            _client.GenerateStreaming(prompt, Config, onToken, ct);

        // Each request already opens a fresh conversation in the Java bridge.
        protected override void ResetSessionNative() { }

        // No Ollama server on the phone: use the prompt + parse + retry path.
        public override Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct = default) =>
            GenerateStructuredByPromptAsync<T>(prompt, jsonSchema, ct);
#endif
    }
}
