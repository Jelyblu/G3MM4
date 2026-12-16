using System;
using System.Threading;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Concrete inference engine that calls the MediaPipe LLM Inference Java API
    /// on Android via <see cref="AndroidJavaObject"/>. This avoids building a
    /// native C plugin — Unity's JNI bridge does all the heavy lifting.
    ///
    /// Every request runs in a fresh session: the game always sends the full
    /// prompt (like the stateless Ollama path), so reusing one session would
    /// pile old prompts into the context until it overflows MaxTokens.
    ///
    /// Requirements:
    ///   1. MediaPipe GenAI dependency (mainTemplate.gradle or an AAR in Plugins/Android)
    ///   2. Quantized .task model in StreamingAssets/Models/
    /// </summary>
    public class MediaPipeEngine : InferenceEngineBase
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _llmInference;
        private AndroidJavaObject _session;
        private string _listenerInterface;
        private readonly object _nativeLock = new object();
#endif

        // ── Native bridge ──────────────────────────────────────────────

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            MediaPipeJni.AttachThread();

            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            using var optionsBuilder = new AndroidJavaObject(MediaPipeJni.OptionsBuilderClass);
            MediaPipeJni.Chain(optionsBuilder, "setModelPath", absoluteModelPath);
            MediaPipeJni.TryChain(optionsBuilder, "setMaxTokens", config.MaxTokens);
            MediaPipeJni.TryChain(optionsBuilder, "setMaxTopK", config.TopK);
            // Older releases took sampling here; newer ones take it per session.
            MediaPipeJni.TryChain(optionsBuilder, "setTemperature", config.Temperature);
            MediaPipeJni.TryChain(optionsBuilder, "setRandomSeed", config.RandomSeed);
            using var options = optionsBuilder.Call<AndroidJavaObject>("build");

            using (var llmClass = new AndroidJavaClass(MediaPipeJni.LlmInferenceClass))
                _llmInference = llmClass.CallStatic<AndroidJavaObject>("createFromOptions", activity, options);

            _listenerInterface = MediaPipeJni.FindListenerInterface();
#else
            throw new PlatformNotSupportedException(
                "MediaPipeEngine only runs on Android devices. Use OllamaEngine in the Editor.");
#endif
        }

        protected override void UnloadModelNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            MediaPipeJni.AttachThread();
            lock (_nativeLock)
            {
                CloseSession();
                _llmInference?.Call("close");
                _llmInference?.Dispose();
                _llmInference = null;
            }
#endif
        }

        protected override string GenerateResponseNative(string prompt)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            MediaPipeJni.AttachThread();
            lock (_nativeLock)
            {
                StartFreshSession();
                _session.Call("addQueryChunk", prompt);
                return _session.Call<string>("generateResponse");
            }
#else
            return string.Empty;
#endif
        }

        protected override string GenerateResponseStreamingNative(
            string prompt,
            Action<string> onToken,
            CancellationToken ct)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            MediaPipeJni.AttachThread();
            lock (_nativeLock)
            {
                if (_listenerInterface == null)
                    throw new InvalidOperationException(
                        "No MediaPipe streaming listener interface found. Run the Android inference test scene to list the API.");

                StartFreshSession();

                var fullResponse = new System.Text.StringBuilder(Config.MaxTokens * 4);
                var done = new ManualResetEventSlim(false);
                Exception streamError = null;

                var listener = new StreamResultListener(
                    _listenerInterface,
                    (partialResult, isDone) =>
                    {
                        if (!ct.IsCancellationRequested && !string.IsNullOrEmpty(partialResult))
                        {
                            fullResponse.Append(partialResult);
                            onToken?.Invoke(partialResult);
                        }
                        if (isDone) done.Set();
                    },
                    ex =>
                    {
                        streamError = ex;
                        done.Set();
                    });

                _session.Call("addQueryChunk", prompt);
                if (!MediaPipeJni.TryCallAnyReturn(_session, "generateResponseAsync", listener))
                    throw new InvalidOperationException("generateResponseAsync is missing in this MediaPipe version.");

                while (!done.Wait(50))
                {
                    if (ct.IsCancellationRequested)
                    {
                        MediaPipeJni.TryCall(_session, "cancelGenerateResponseAsync");
                        throw new OperationCanceledException(ct);
                    }
                }

                if (streamError != null)
                    throw streamError;

                return fullResponse.ToString();
            }
#else
            return string.Empty;
#endif
        }

        protected override void ResetSessionNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            MediaPipeJni.AttachThread();
            lock (_nativeLock) CloseSession();
#endif
        }

        // ── Helpers ────────────────────────────────────────────────────

#if UNITY_ANDROID && !UNITY_EDITOR
        private void StartFreshSession()
        {
            CloseSession();

            using var sessionOptionsBuilder = new AndroidJavaObject(MediaPipeJni.SessionOptionsBuilderClass);
            MediaPipeJni.TryChain(sessionOptionsBuilder, "setTopK", Config.TopK);
            MediaPipeJni.TryChain(sessionOptionsBuilder, "setTemperature", Config.Temperature);
            MediaPipeJni.TryChain(sessionOptionsBuilder, "setRandomSeed", Config.RandomSeed);
            using var sessionOptions = sessionOptionsBuilder.Call<AndroidJavaObject>("build");

            using var sessionClass = new AndroidJavaClass(MediaPipeJni.SessionClass);
            _session = sessionClass.CallStatic<AndroidJavaObject>("createFromOptions", _llmInference, sessionOptions);
        }

        private void CloseSession()
        {
            if (_session == null) return;
            MediaPipeJni.TryCall(_session, "close");
            _session.Dispose();
            _session = null;
        }

        /// <summary>
        /// Java proxy for MediaPipe's streaming listener. The interface name
        /// changed between releases, so it is resolved at load time.
        /// </summary>
        private class StreamResultListener : AndroidJavaProxy
        {
            private readonly Action<string, bool> _onResult;
            private readonly Action<Exception> _onError;

            public StreamResultListener(string javaInterface, Action<string, bool> onResult, Action<Exception> onError)
                : base(javaInterface)
            {
                _onResult = onResult;
                _onError = onError;
            }

            // Called by MediaPipe for each partial result.
            void run(string partialResult, bool done)
            {
                try { _onResult?.Invoke(partialResult, done); }
                catch (Exception ex) { _onError?.Invoke(ex); }
            }
        }
#endif
    }
}
