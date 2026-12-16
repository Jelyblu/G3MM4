using System;
using UnityEngine;

namespace G3MM4.Gameplay.Shards.Data
{
    /// <summary>
    /// Every shard in the game, so saved shard ids can be turned back into
    /// assets outside the case that owns them (the Lobby loadout needs this).
    /// Filled by <c>G3MM4/Data/Seed Shard Loadout</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "RuneShardCatalog", menuName = "G3MM4/Data/Rune Shard Catalog")]
    public class RuneShardCatalog : ScriptableObject
    {
        [SerializeField] private RuneShard[] _shards;

        public RuneShard[] Shards => _shards ?? new RuneShard[0];

        public RuneShard Find(string runeId)
        {
            if (string.IsNullOrEmpty(runeId)) return null;
            foreach (var shard in Shards)
                if (shard != null && string.Equals(shard.RuneId, runeId, StringComparison.Ordinal))
                    return shard;
            return null;
        }
    }
}
