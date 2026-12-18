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

        /// <summary>The scene a run starts with: the first .tscn/.scn on the command line, else the project's main scene.</summary>
        public static string LaunchedScene(string[] commandLineArgs, string mainScene)
        {
            foreach (string arg in commandLineArgs ?? System.Array.Empty<string>())
                if (arg == "--") break;
                else if (arg.EndsWith(".tscn") || arg.EndsWith(".scn")) return arg;
            return mainScene;
        }
    }
}
