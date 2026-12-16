using System;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>
    /// Engine over an <see cref="IOnDeviceLlm"/>: the Android half of Unity's <c>GemmaEngine</c>
    /// (LiteRT-LM) and <c>MediaPipeEngine</c>. No grammar-constrained decoding on the phone, so
    /// structured output uses the base prompt + parse + retry path.
    /// </summary>
    public sealed class OnDeviceEngineCore : InferenceEngineCore
    {
        private readonly IOnDeviceLlm _llm;

        /// <param name="platformModelFile">
        /// File to load instead of the scene's configured one (Gemma loads a .litertlm on Android),
        /// or null to keep the configured file.
        /// </param>
        public OnDeviceEngineCore(IOnDeviceLlm llm, string platformModelFile = null)
        {
            _llm = llm ?? throw new ArgumentNullException(nameof(llm));
            PlatformModelFile = platformModelFile;
        }

        /// <summary>File loaded instead of the configured one, or null/empty to keep it. Read at each load.</summary>
        public string PlatformModelFile { get; set; }

        protected override string PlatformModelFileName(string configured) =>
            string.IsNullOrEmpty(PlatformModelFile) ? configured : PlatformModelFile;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config) =>
            _llm.Load(absoluteModelPath, config);

        protected override void UnloadModelNative() => _llm.Dispose();

        protected override string GenerateResponseNative(string prompt) => _llm.Generate(prompt, Config);

        protected override string GenerateResponseStreamingNative(string prompt, Action<string> onToken, CancellationToken ct) =>
            _llm.GenerateStreaming(prompt, Config, onToken, ct);

        protected override void ResetSessionNative() => _llm.ResetSession();
    }
}
