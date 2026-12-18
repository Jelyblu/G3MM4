namespace G3MM4.Interrogation
{
    /// <summary>
    /// Carries the difficulty chosen in the Lobby into the case scene.
    /// Null when a case scene is played on its own, so each scene can fall
    /// back to its own Inspector default.
    /// </summary>
    public static class InterrogationDifficultySession
    {
        public static InterrogationDifficulty? Current { get; private set; }

        public static void Set(InterrogationDifficulty difficulty) => Current = difficulty;

        public static InterrogationDifficulty Resolve(InterrogationDifficulty fallback) =>
            Current ?? fallback;

        /// <summary>For test drivers: a choice left by an earlier run must not leak in; the Lobby sets it again on entering a case.</summary>
        public static void Clear() => Current = null;
    }
}
