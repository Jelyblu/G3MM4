using System.Collections.Generic;
using System.Linq;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Lists which on-device runtime classes the APK really contains. If a call fails on the
    /// phone, this report says whether the plugin, the LiteRT-LM library or a method is missing,
    /// without a debugger. The reflection runs inside the G3MM4LiteRtLm plugin. Main thread only.
    /// </summary>
    public static class AndroidApiProbe
    {
        private static readonly (string Class, string[] Methods)[] LiteRtExpected =
        {
            (AndroidRuntime.LiteRtPluginClass, new[] { "load", "generate", "cancel", "release", "resetSession", "close" }),
            (AndroidRuntime.LiteRtEngineClass, new[] { "initialize", "createConversation", "close" }),
            (AndroidRuntime.LiteRtPackage + "Conversation", new[] { "sendMessage", "sendMessageAsync", "cancelProcess", "close" }),
        };

        private static readonly (string Class, string[] Methods)[] MediaPipeExpected =
        {
            (AndroidRuntime.MediaPipeLlmInferenceClass, new[] { "createFromOptions", "close" }),
            (AndroidRuntime.MediaPipeSessionClass, new[] { "createFromOptions", "addQueryChunk", "generateResponse", "generateResponseAsync" }),
        };

        public static IReadOnlyList<string> Run()
        {
            var lines = new List<string>();
            if (!GemmaEngine.RunsOnDevice)
            {
                lines.Add("La revisión del runtime solo corre en un dispositivo Android.");
                return lines;
            }

            if (!Engine.HasSingleton(AndroidRuntime.LiteRtPluginSingleton))
            {
                lines.Add("FALTA el plugin del puente (G3MM4LiteRtLm no está en el APK)");
                return lines;
            }

            var plugin = Engine.GetSingleton(AndroidRuntime.LiteRtPluginSingleton);
            lines.Add("LiteRT-LM:");
            Check(plugin, LiteRtExpected, lines);
            lines.Add("OK plugin del puente");

            // MediaPipe is optional; report it only when the APK still carries it.
            if (plugin.Call("classExists", AndroidRuntime.MediaPipeLlmInferenceClass).AsBool())
            {
                lines.Add("MediaPipe (opcional):");
                Check(plugin, MediaPipeExpected, lines);
            }
            return lines;
        }

        /// <summary>Proportional set size of the app in KB, or 0 when unknown (Android's Debug.getPss).</summary>
        public static long ReadMemoryKb()
        {
            if (!GemmaEngine.RunsOnDevice || !Engine.HasSingleton(AndroidRuntime.LiteRtPluginSingleton)) return 0;
            return Engine.GetSingleton(AndroidRuntime.LiteRtPluginSingleton).Call("processPssKb").AsInt64();
        }

        private static void Check(GodotObject plugin, (string Class, string[] Methods)[] expected, List<string> lines)
        {
            foreach (var entry in expected)
            {
                string shortName = entry.Class.Substring(entry.Class.LastIndexOf('.') + 1);
                if (!plugin.Call("classExists", entry.Class).AsBool())
                {
                    lines.Add($"  FALTA clase {shortName}");
                    continue;
                }
                var present = plugin.Call("classMethods", entry.Class).AsStringArray();
                var missing = entry.Methods.Where(m => !present.Contains(m)).ToArray();
                lines.Add(missing.Length == 0
                    ? $"  OK {shortName}"
                    : $"  {shortName}: faltan {string.Join(", ", missing)}");
            }
        }
    }
}
