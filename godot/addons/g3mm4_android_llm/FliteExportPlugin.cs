#if TOOLS
using System;
using System.IO;
using G3MM4.Game.Speech;
using Godot;

namespace G3MM4.Addons.AndroidLlm
{
    /// <summary>
    /// Packs libg3mm4_flite (Tools/Flite/build_flite.sh, not committed) into exports: the APK's
    /// lib/arm64-v8a and next to a Linux binary. An Android export without it, or with one older
    /// than its sources, fails like a stale LiteRT-LM AAR does, so no APK ships silently on the OS
    /// voices. Other platforms speak with the OS voices and need nothing.
    /// </summary>
    [Tool]
    public partial class FliteExportPlugin : EditorExportPlugin
    {
        private const string Dir = "res://Tools/Flite/";
        private static readonly string[] Sources = { "g3mm4_flite.c", "build_flite.sh" };

        public static string LibraryPath(string platform) => $"{Dir}bin/{platform}/{FliteSynthesizer.LibraryFile}";

        /// <summary>The problem with this platform's library, or null if it is there and newer than its sources.</summary>
        public static string Problem(string platform)
        {
            string lib = ProjectSettings.GlobalizePath(LibraryPath(platform));
            const string Fix = "Rebuild it: godot/Tools/Flite/build_flite.sh";
            if (!File.Exists(lib)) return $"no Flite library for {platform} ({LibraryPath(platform)}). {Fix}";
            DateTime built = File.GetLastWriteTimeUtc(lib);
            foreach (string source in Sources)
            {
                string file = ProjectSettings.GlobalizePath(Dir + source);
                if (File.Exists(file) && File.GetLastWriteTimeUtc(file) > built)
                    return $"the Flite library for {platform} is older than {source}. {Fix}";
            }
            return null;
        }

        public override string _GetName() => "G3MM4Flite";

        // Without it Godot never asks this plugin for its Android libraries, and the stale guard below never runs.
        public override bool _SupportsPlatform(EditorExportPlatform platform) => true;

        public override void _ExportBegin(string[] features, bool isDebug, string path, uint flags)
        {
            if (Array.IndexOf(features, "android") >= 0)
                AddLibrary("android-arm64", new[] { "arm64" });
            else if (Array.IndexOf(features, "linuxbsd") >= 0 && Array.IndexOf(features, "x86_64") >= 0)
                AddLibrary("linux-x86_64", Array.Empty<string>());
        }

        // As PluginAarCheck does: a path that cannot exist makes Gradle fail the export with the reason in its name.
        public override string[] _GetAndroidLibraries(EditorExportPlatform platform, bool debug) =>
            Problem("android-arm64") == null
                ? Array.Empty<string>()
                : new[] { $"{AndroidLlmExportPlugin.Bin}MISSING-or-STALE-libg3mm4_flite-run-Tools-Flite-build_flite.sh.aar" };

        private void AddLibrary(string platform, string[] tags)
        {
            string problem = Problem(platform);
            if (problem != null)
            {
                if (platform.StartsWith("android")) GD.PushError($"[G3MM4 Flite] Export stopped: {problem}");
                else GD.PushWarning($"[G3MM4 Flite] {problem} The game will speak with the OS voices.");
                return;
            }
            AddSharedObject(ProjectSettings.GlobalizePath(LibraryPath(platform)), tags, "");
        }
    }
}
#endif
