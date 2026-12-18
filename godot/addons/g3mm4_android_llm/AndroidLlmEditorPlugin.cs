#if TOOLS
using Godot;

namespace G3MM4.Addons.AndroidLlm
{
    /// <summary>
    /// Registers the export plugins that pack the G3MM4 Android LLM plugins into Gradle builds and
    /// libg3mm4_flite into exports, and the "Check Android Setup" tool menu.
    /// </summary>
    [Tool]
    public partial class AndroidLlmEditorPlugin : EditorPlugin
    {
        private const string CheckMenu = "G3MM4: Check Android Setup";
        private AndroidLlmExportPlugin _export;
        private FliteExportPlugin _flite;

        public override void _EnterTree()
        {
            _export = new AndroidLlmExportPlugin();
            AddExportPlugin(_export);
            _flite = new FliteExportPlugin();
            AddExportPlugin(_flite);
            AddToolMenuItem(CheckMenu, Callable.From(AndroidSetupChecker.ShowReport));
        }

        public override void _ExitTree()
        {
            RemoveToolMenuItem(CheckMenu);
            RemoveExportPlugin(_export);
            RemoveExportPlugin(_flite);
            _export = null;
            _flite = null;
        }
    }

    [Tool]
    public partial class AndroidLlmExportPlugin : EditorExportPlugin
    {
        public const string Bin = "res://addons/g3mm4_android_llm/bin/";

        /// <summary>Export option (Android preset) that opts MediaPipe in.</summary>
        public const string IncludeMediaPipeOption = "g3mm4/include_mediapipe";

        /// <summary>
        /// MediaPipe is opt-in: it is a comparison runtime, not the game's. It goes in only when the preset ticks the option
        /// and its AAR was built.
        /// </summary>
        private bool IncludeMediaPipe =>
            GetOption(IncludeMediaPipeOption).AsBool() && FileAccess.FileExists(Bin + "G3MM4MediaPipe-release.aar");

        public override Godot.Collections.Array<Godot.Collections.Dictionary> _GetExportOptions(EditorExportPlatform platform) =>
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new Godot.Collections.Dictionary
                {
                    ["option"] = new Godot.Collections.Dictionary
                    {
                        ["name"] = IncludeMediaPipeOption,
                        ["type"] = (int)Variant.Type.Bool
                    },
                    ["default_value"] = false
                }
            };

        public override string _GetName() => "G3MM4AndroidLlm";

        public override bool _SupportsPlatform(EditorExportPlatform platform) => platform is EditorExportPlatformAndroid;

        public override string[] _GetAndroidLibraries(EditorExportPlatform platform, bool debug)
        {
            string flavor = debug ? "debug" : "release";
            string liteRt = PluginAarCheck.AarPath(debug);
            string problem = PluginAarCheck.Problem(debug) ?? PluginAarCheck.RuntimeMismatch();
            if (problem != null)
            {
                GD.PushError($"[G3MM4 Android LLM] Export stopped: {problem}");
                // A path that cannot exist, so Gradle fails the export with the reason in its name.
                liteRt = $"{Bin}STALE-LiteRtLm-AAR-rebuild-with-copyAarsToAddon-{flavor}.aar";
            }
            return IncludeMediaPipe
                ? new[] { liteRt, $"{Bin}G3MM4MediaPipe-{flavor}.aar" }
                : new[] { liteRt };
        }

        // Since Android 11 an app only sees the services it declares: without this query the phone's
        // TextToSpeech finds no engine and the «Escuchar» buttons never show (speech.md).
        public const string TtsQuery =
            "<queries><intent><action android:name=\"android.intent.action.TTS_SERVICE\" /></intent></queries>";

        public override string _GetAndroidManifestElementContents(EditorExportPlatform platform, bool debug) =>
            platform is EditorExportPlatformAndroid ? TtsQuery : "";

        // A local AAR does not carry its Maven dependencies into the app, so they are listed here.
        // This, not the AAR, decides the runtime the phone runs: PluginAarCheck keeps it equal to
        // the one litertlm/build.gradle compiles against.
        public override string[] _GetAndroidDependencies(EditorExportPlatform platform, bool debug) =>
            IncludeMediaPipe
                ? new[] { PluginAarCheck.LiteRtLmDependency, "com.google.mediapipe:tasks-genai:0.10.24" }
                : new[] { PluginAarCheck.LiteRtLmDependency };
    }
}
#endif
