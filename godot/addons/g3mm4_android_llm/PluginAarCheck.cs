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
