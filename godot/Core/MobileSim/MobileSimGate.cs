namespace G3MM4.MobileSim
{
    /// <summary>
    /// When the desktop mobile simulator may run. A real phone has its own keyboard and touch, and
    /// a headless run has no screen to show one on, so both win over every way of turning it on.
    /// The per-developer setting only counts in a game run from the editor, and never in a test or
    /// tool scene: the file in user:// is shared by every checkout of the project and must not leak
    /// into flow tests or screenshots. The explicit flag works anywhere else.
    /// </summary>
    public static class MobileSimGate
    {
        public const string CommandLineFlag = "--mobile-sim";

        public static bool ShouldRun(bool enabledInSettings, bool flagGiven, bool isMobile, bool isHeadless,
            bool isEditorRun, string launchedScene)
        {
            if (isMobile || isHeadless) return false;
            if (flagGiven) return true;
            return enabledInSettings && isEditorRun && !IsTestOrToolScene(launchedScene);
        }

        public static bool IsTestOrToolScene(string scenePath) =>
            !string.IsNullOrEmpty(scenePath)
            && (scenePath.StartsWith("res://Scenes/Test/") || scenePath.StartsWith("res://Tools/"));

        /// <summary>
        /// The scene a run starts with, as a res:// path: the first scene on the command line, else
        /// the project's main scene. <paramref name="toResPath"/> turns uid:// and relative or
        /// absolute paths into res:// ones (it needs the engine); without it they pass unchanged.
        /// </summary>
        public static string LaunchedScene(string[] commandLineArgs, string mainScene, System.Func<string, string> toResPath = null)
        {
            string found = mainScene;
            foreach (string arg in commandLineArgs ?? System.Array.Empty<string>())
            {
                if (arg == "--") break;
                if (arg.EndsWith(".tscn") || arg.EndsWith(".scn") || arg.StartsWith("uid://")) { found = arg; break; }
            }
            return string.IsNullOrEmpty(found) || toResPath == null ? found : toResPath(found);
        }
    }
}
