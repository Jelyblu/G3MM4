using UnityEngine;

namespace G3MM4.Gameplay.Shards.Runtime
{
    /// <summary>
    /// Carries the loadout from the Lobby into the case scene. Null when a
    /// case scene is played on its own, and systems then behave as before.
    /// </summary>
    public static class ShardLoadoutSession
    {
        public static ShardLoadoutSnapshot Current { get; private set; }

        public static void Set(ShardLoadoutSnapshot snapshot) => Current = snapshot;

        public static void Clear() => Current = null;

        // Static state survives Play Mode restarts when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = null;
    }
}
