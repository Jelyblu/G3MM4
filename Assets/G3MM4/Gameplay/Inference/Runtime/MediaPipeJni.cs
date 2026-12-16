using System;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Small JNI helpers for <see cref="MediaPipeEngine"/>. The MediaPipe
    /// GenAI Java API has moved setters between releases (temperature and
    /// seed went from the engine options to the session options), so
    /// optional setters are called with <see cref="TryChain"/> and a missing
    /// one is skipped instead of failing the whole model load.
    /// </summary>
    public static class MediaPipeJni
    {
        public const string Package = "com.google.mediapipe.tasks.genai.llminference.";
        public const string LlmInferenceClass = Package + "LlmInference";
        public const string OptionsBuilderClass = Package + "LlmInference$LlmInferenceOptions$Builder";
        public const string SessionClass = Package + "LlmInferenceSession";
        public const string SessionOptionsBuilderClass = Package + "LlmInferenceSession$LlmInferenceSessionOptions$Builder";

        /// <summary>Listener interfaces used by different releases, newest first.</summary>
        public static readonly string[] ListenerInterfaces =
        {
            Package + "ProgressListener",
            Package + "LlmInferenceSession$ResultListener",
            Package + "LlmInference$ResultListener",
        };

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Native calls run on thread-pool threads (Task.Run). JNI needs the
        /// thread attached to the VM first; attaching twice is harmless.
        /// </summary>
        public static void AttachThread() => AndroidJNI.AttachCurrentThread();

        /// <summary>Calls a required builder setter and releases the returned builder reference.</summary>
        public static void Chain(AndroidJavaObject builder, string method, params object[] args)
        {
            using (builder.Call<AndroidJavaObject>(method, args)) { }
        }

        /// <summary>Calls an optional builder setter. Returns false when this MediaPipe version lacks it.</summary>
        public static bool TryChain(AndroidJavaObject builder, string method, params object[] args)
        {
            try
            {
                Chain(builder, method, args);
                return true;
            }
            catch (AndroidJavaException)
            {
                return false;
            }
        }

        /// <summary>Calls an optional void method (for example a cancel that older versions lack).</summary>
        public static bool TryCall(AndroidJavaObject target, string method, params object[] args)
        {
            if (target == null) return false;
            try
            {
                target.Call(method, args);
                return true;
            }
            catch (AndroidJavaException)
            {
                return false;
            }
        }

        /// <summary>
        /// Calls a method whose return type changed between releases (void in
        /// older ones, a future in newer ones). JNI looks methods up by full
        /// signature, so both shapes are tried. The return value is dropped.
        /// </summary>
        public static bool TryCallAnyReturn(AndroidJavaObject target, string method, params object[] args)
        {
            try
            {
                using (target.Call<AndroidJavaObject>(method, args)) { }
                return true;
            }
            catch (AndroidJavaException)
            {
                return TryCall(target, method, args);
            }
        }

        public static bool ClassExists(string className)
        {
            try
            {
                using (var cls = new AndroidJavaClass("java.lang.Class"))
                using (cls.CallStatic<AndroidJavaObject>("forName", className)) { }
                return true;
            }
            catch (AndroidJavaException)
            {
                return false;
            }
        }

        /// <summary>First listener interface that exists in the bundled MediaPipe, or null.</summary>
        public static string FindListenerInterface()
        {
            foreach (var name in ListenerInterfaces)
                if (ClassExists(name)) return name;
            return null;
        }

        /// <summary>Public method names of a Java class, for the on-device API probe.</summary>
        public static string[] MethodNames(string className)
        {
            try
            {
                using (var cls = new AndroidJavaClass("java.lang.Class"))
                using (var target = cls.CallStatic<AndroidJavaObject>("forName", className))
                {
                    var methods = target.Call<AndroidJavaObject[]>("getMethods");
                    var names = new string[methods.Length];
                    for (int i = 0; i < methods.Length; i++)
                    {
                        names[i] = methods[i].Call<string>("getName");
                        methods[i].Dispose();
                    }
                    return names;
                }
            }
            catch (AndroidJavaException)
            {
                return null;
            }
        }
#else
        public static void AttachThread() { }
        public static bool ClassExists(string className) => false;
        public static string FindListenerInterface() => null;
        public static string[] MethodNames(string className) => null;
#endif
    }
}
