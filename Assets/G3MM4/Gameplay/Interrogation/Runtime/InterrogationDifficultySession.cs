using UnityEngine;
using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Gameplay.Interrogation.Runtime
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

        // Static state survives Play Mode restarts when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = null;
    }
}
