namespace G3MM4.MobileSim
{
    /// <summary>
    /// When the desktop mobile simulator may run. A real phone has its own keyboard and touch, and
    /// a headless run has no screen to show one on, so both win over every way of turning it on.
    /// </summary>
    public static class MobileSimGate
    {
        public const string CommandLineFlag = "--mobile-sim";

        public static bool ShouldRun(bool enabledInSettings, bool flagGiven, bool isMobile, bool isHeadless) =>
            !isMobile && !isHeadless && (enabledInSettings || flagGiven);
    }
}
