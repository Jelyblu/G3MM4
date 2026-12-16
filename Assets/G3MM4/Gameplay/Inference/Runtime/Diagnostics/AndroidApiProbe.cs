using System.Collections.Generic;
using System.Linq;

namespace G3MM4.Gameplay.Inference.Runtime.Diagnostics
{
    /// <summary>
    /// Lists which on-device runtime classes the APK really contains. If a call
    /// fails on the phone, this report says whether the bridge, the LiteRT-LM
    /// library or a method is missing, without needing a debugger.
    /// </summary>
    public static class AndroidApiProbe
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string LiteRtPackage = "com.google.ai.edge.litertlm.";

        private static readonly Expectation[] LiteRtExpected =
        {
            new Expectation(LiteRtLmClient.BridgeClass, new[] { "load", "generate", "generateAsync", "cancel", "release", "close" }),
            new Expectation(LiteRtLmClient.EngineClass, new[] { "initialize", "createConversation", "close" }),
            new Expectation(LiteRtPackage + "Conversation", new[] { "sendMessage", "sendMessageAsync", "cancelProcess", "close" }),
        };

        private static readonly Expectation[] MediaPipeExpected =
        {
            new Expectation(MediaPipeJni.LlmInferenceClass, new[] { "createFromOptions", "close" }),
            new Expectation(MediaPipeJni.SessionClass, new[] { "createFromOptions", "addQueryChunk", "generateResponse", "generateResponseAsync" }),
        };
#endif

        public static IReadOnlyList<string> Run()
        {
            var lines = new List<string>();
#if UNITY_ANDROID && !UNITY_EDITOR
            lines.Add("LiteRT-LM:");
            Check(LiteRtExpected, lines);
            lines.Add(MediaPipeJni.ClassExists(LiteRtLmClient.ListenerInterface)
                ? "OK listener del puente"
                : "FALTA el listener del puente (LiteRtLmBridge.java no se compiló)");

            // MediaPipe is optional now; report it only when the APK still carries it.
            if (MediaPipeJni.ClassExists(MediaPipeJni.LlmInferenceClass))
            {
                lines.Add("MediaPipe (opcional):");
                Check(MediaPipeExpected, lines);
            }
#else
            lines.Add("La revisión del runtime solo corre en un dispositivo Android.");
#endif
            return lines;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Check(Expectation[] expected, List<string> lines)
        {
            foreach (var entry in expected)
            {
                string shortName = entry.Class.Substring(entry.Class.LastIndexOf('.') + 1);
                var present = MediaPipeJni.MethodNames(entry.Class);
                if (present == null)
                {
                    lines.Add($"  FALTA clase {shortName}");
                    continue;
                }
                var missing = entry.Methods.Where(m => !present.Contains(m)).ToArray();
                lines.Add(missing.Length == 0
                    ? $"  OK {shortName}"
                    : $"  {shortName}: faltan {string.Join(", ", missing)}");
            }
        }

        private sealed class Expectation
        {
            public Expectation(string className, string[] methods)
            {
                Class = className;
                Methods = methods;
            }

            public string Class { get; }
            public string[] Methods { get; }
        }
#endif
    }
}
