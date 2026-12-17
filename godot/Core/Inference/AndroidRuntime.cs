namespace G3MM4.Inference
{
    /// <summary>
    /// Names and settings shared by the Godot Android plugins (godot/android/plugins) and the
    /// C# code that calls them. Plugin and Java class names must match the Kotlin sources.
    /// </summary>
    public static class AndroidRuntime
    {
        public const string LiteRtPluginSingleton = "G3MM4LiteRtLm";
        public const string MediaPipePluginSingleton = "G3MM4MediaPipe";
        public const string LiteRtPluginClass = "com.g3mm4.inference.litertlm.LiteRtLmPlugin";
        public const string MediaPipePluginClass = "com.g3mm4.inference.mediapipe.MediaPipePlugin";

        public const string LiteRtPackage = "com.google.ai.edge.litertlm.";
        public const string LiteRtEngineClass = LiteRtPackage + "Engine";

        public const string MediaPipePackage = "com.google.mediapipe.tasks.genai.llminference.";
        public const string MediaPipeLlmInferenceClass = MediaPipePackage + "LlmInference";
        public const string MediaPipeSessionClass = MediaPipePackage + "LlmInferenceSession";

        /// <summary>Context window (prompt + answer). Bigger costs memory on the phone.</summary>
        public const int LiteRtContextTokens = 4096;

        /// <summary>LiteRT-LM needs top-p; InferenceConfig has none, so this is Gemma's usual value.</summary>
        public const double LiteRtTopP = 0.95;

        /// <summary>
        /// The plugin's backend name. The shared model always asks for GPU or CPU explicitly
        /// (<see cref="OnDeviceBackendPolicy"/>); Auto and NPU fall to CPU here. GPU needs the
        /// OpenCL uses-native-library entries, which the LiteRT-LM plugin's manifest declares.
        /// </summary>
        public static string BackendName(AccelerationBackend backend) =>
            backend == AccelerationBackend.GPU ? "GPU" : "CPU";
    }
}
