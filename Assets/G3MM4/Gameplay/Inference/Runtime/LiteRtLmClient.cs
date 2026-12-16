using System;
using System.Text;
using System.Threading;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// C# side of <c>Assets/Plugins/Android/LiteRtLmBridge.java</c>, the Java
    /// facade over Google's LiteRT-LM runtime. Plain class (not a component)
    /// so <see cref="GemmaEngine"/> can use it without a second engine type.
    /// All methods block and are meant for InferenceEngineBase's worker threads.
    /// </summary>
    public sealed class LiteRtLmClient : IDisposable
    {
        public const string BridgeClass = "com.g3mm4.inference.LiteRtLmBridge";
        public const string ListenerInterface = BridgeClass + "$Listener";
        public const string EngineClass = "com.google.ai.edge.litertlm.Engine";

        /// <summary>Context window (prompt + answer). Bigger costs memory on the phone.</summary>
        public const int ContextTokens = 4096;

        /// <summary>LiteRT-LM needs top-p; InferenceConfig has none, so this is Gemma's usual value.</summary>
        public const double TopP = 0.95;

        /// <summary>
        /// Auto runs on CPU for now: the GPU backend also needs OpenCL entries in
        /// the Android manifest, which the project does not have yet.
        /// </summary>
        public static string BackendName(AccelerationBackend backend) =>
            backend == AccelerationBackend.GPU ? "GPU" : "CPU";

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _bridge;

        public void Load(string modelPath, InferenceConfig config, string cacheDir)
        {
            MediaPipeJni.AttachThread();
            _bridge = new AndroidJavaObject(BridgeClass);
            _bridge.Call("load", modelPath, BackendName(config.Backend),
                Math.Max(ContextTokens, config.MaxTokens), cacheDir ?? string.Empty);
        }

        public string Generate(string prompt, InferenceConfig config)
        {
            MediaPipeJni.AttachThread();
            return _bridge.Call<string>("generate", prompt, config.TopK, TopP, (double)config.Temperature, config.RandomSeed);
        }

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct)
        {
            MediaPipeJni.AttachThread();
            var full = new StringBuilder();
            var done = new ManualResetEventSlim(false);
            string error = null;

            var listener = new Listener(
                token =>
                {
                    if (ct.IsCancellationRequested || string.IsNullOrEmpty(token)) return;
                    full.Append(token);
                    onToken?.Invoke(token);
                },
                () => done.Set(),
                message => { error = message ?? "LiteRT-LM error"; done.Set(); });

            try
            {
                _bridge.Call("generateAsync", prompt, config.TopK, TopP, (double)config.Temperature, config.RandomSeed, listener);
                while (!done.Wait(50))
                {
                    if (!ct.IsCancellationRequested) continue;
                    _bridge.Call("cancel");
                    throw new OperationCanceledException(ct);
                }
            }
            finally
            {
                _bridge.Call("release");
            }

            if (error != null) throw new InvalidOperationException(error);
            return full.ToString();
        }

        public void Dispose()
        {
            if (_bridge == null) return;
            MediaPipeJni.AttachThread();
            try { _bridge.Call("close"); }
            finally
            {
                _bridge.Dispose();
                _bridge = null;
            }
        }

        private sealed class Listener : AndroidJavaProxy
        {
            private readonly Action<string> _onToken;
            private readonly Action _onDone;
            private readonly Action<string> _onError;

            public Listener(Action<string> onToken, Action onDone, Action<string> onError) : base(ListenerInterface)
            {
                _onToken = onToken;
                _onDone = onDone;
                _onError = onError;
            }

            // Names and signatures must match LiteRtLmBridge.Listener in Java.
            void onToken(string token) => _onToken(token);
            void onDone() => _onDone();
            void onError(string message) => _onError(message);
        }
#else
        public void Load(string modelPath, InferenceConfig config, string cacheDir) =>
            throw new PlatformNotSupportedException("LiteRT-LM only runs on Android devices.");

        public string Generate(string prompt, InferenceConfig config) => string.Empty;

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct) =>
            string.Empty;

        public void Dispose() { }
#endif
    }
}
