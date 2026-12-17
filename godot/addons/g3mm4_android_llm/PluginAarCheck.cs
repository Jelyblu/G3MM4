#if TOOLS
using System;
using System.IO;
using G3MM4.Game.Inference;
using Godot;

namespace G3MM4.Addons.AndroidLlm
{
    /// <summary>
    /// Which LiteRT-LM AAR an export packs, and whether it is current. The AAR name carries the
    /// protocol its Kotlin speaks (copyAarsToAddon reads it from LiteRtLmPlugin.kt), so asking for
    /// the protocol the C# side expects makes a mismatched AAR a missing file, and Gradle fails the
    /// export. On 2026-12-17 an APK shipped protocol-1 AARs to a phone that this build refused.
    /// </summary>
    public static class PluginAarCheck
    {
        private const string SourceDir = "res://android/plugins/litertlm/src";
        private const string GradleFile = "res://android/plugins/litertlm/build.gradle";

        /// <summary>
        /// The LiteRT-LM runtime the APK ships. 0.18.0 could not open gemma-4-E2B-it.litertlm after
        /// its 2026-12-14 update (embedder weights in TFLiteWeights sections, "Failed to open
        /// tflite_weights:tf_lite_embedder"); 0.21.0 loads it (reproduced on desktop with litert-lm-api).
        /// </summary>
        public const string LiteRtLmDependency = "com.google.ai.edge.litertlm:litertlm-android:0.21.0";

        /// <summary>The plugin must compile against the same runtime the APK ships, or null if it does.</summary>
        public static string RuntimeMismatch()
        {
            string gradle = ProjectSettings.GlobalizePath(GradleFile);
            if (!File.Exists(gradle)) return null;
            return File.ReadAllText(gradle).Contains($"'{LiteRtLmDependency}'")
                ? null
                : $"litertlm/build.gradle does not compile against {LiteRtLmDependency}, the runtime the APK ships. Make them equal and rebuild the AAR.";
        }

        public static string AarPath(bool debug) =>
            $"{AndroidLlmExportPlugin.Bin}G3MM4LiteRtLm-p{AndroidLlmPluginClient.ProtocolVersion}-{(debug ? "debug" : "release")}.aar";

        /// <summary>The problem with the AAR an export would pack, or null if it is present and newer than its Kotlin.</summary>
        public static string Problem(bool debug)
        {
            string aar = ProjectSettings.GlobalizePath(AarPath(debug));
            if (!File.Exists(aar))
                return $"no LiteRT-LM AAR for protocol {AndroidLlmPluginClient.ProtocolVersion} ({AarPath(debug)}). " +
                       "Rebuild it: gradle -p godot/android/plugins :litertlm:copyAarsToAddon";
            DateTime built = File.GetLastWriteTimeUtc(aar);
            string src = ProjectSettings.GlobalizePath(SourceDir);
            if (!Directory.Exists(src)) return null;
            foreach (string file in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
                if (File.GetLastWriteTimeUtc(file) > built)
                    return $"the LiteRT-LM AAR is older than {Path.GetFileName(file)}. " +
                           "Rebuild it: gradle -p godot/android/plugins :litertlm:copyAarsToAddon";
            return null;
        }
    }
}
#endif
