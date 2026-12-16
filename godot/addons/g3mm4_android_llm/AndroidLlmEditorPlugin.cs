#if TOOLS
using Godot;

namespace G3MM4.Addons.AndroidLlm
{
    /// <summary>
    /// Registers the export plugin that packs the G3MM4 Android LLM plugins into Gradle builds
    /// (Unity: mainTemplate.gradle) and the "Check Android Setup" tool menu.
    /// </summary>
    [Tool]
    public partial class AndroidLlmEditorPlugin : EditorPlugin
    {
        private const string CheckMenu = "G3MM4: Check Android Setup";
        private AndroidLlmExportPlugin _export;

        public override void _EnterTree()
        {
            _export = new AndroidLlmExportPlugin();
            AddExportPlugin(_export);
            AddToolMenuItem(CheckMenu, Callable.From(AndroidSetupChecker.ShowReport));
        }

        public override void _ExitTree()
        {
            RemoveToolMenuItem(CheckMenu);
            RemoveExportPlugin(_export);
            _export = null;
        }
    }

    [Tool]
    public partial class AndroidLlmExportPlugin : EditorExportPlugin
    {
        public const string Bin = "res://addons/g3mm4_android_llm/bin/";

        /// <summary>
        /// MediaPipe only goes in when its AAR was built, like the commented-out line in Unity's
        /// mainTemplate.gradle: it is a comparison runtime, not the game's.
        /// </summary>
        public static bool IncludeMediaPipe => FileAccess.FileExists(Bin + "G3MM4MediaPipe-release.aar");

        public override string _GetName() => "G3MM4AndroidLlm";

        public override bool _SupportsPlatform(EditorExportPlatform platform) => platform is EditorExportPlatformAndroid;

        public override string[] _GetAndroidLibraries(EditorExportPlatform platform, bool debug)
        {
            string flavor = debug ? "debug" : "release";
            return IncludeMediaPipe
                ? new[] { $"{Bin}G3MM4LiteRtLm-{flavor}.aar", $"{Bin}G3MM4MediaPipe-{flavor}.aar" }
                : new[] { $"{Bin}G3MM4LiteRtLm-{flavor}.aar" };
        }

        // A local AAR does not carry its Maven dependencies into the app, so they are listed here.
        public override string[] _GetAndroidDependencies(EditorExportPlatform platform, bool debug) =>
            IncludeMediaPipe
                ? new[] { "com.google.ai.edge.litertlm:litertlm-android:0.18.0", "com.google.mediapipe:tasks-genai:0.10.24" }
                : new[] { "com.google.ai.edge.litertlm:litertlm-android:0.18.0" };
    }
}
#endif
