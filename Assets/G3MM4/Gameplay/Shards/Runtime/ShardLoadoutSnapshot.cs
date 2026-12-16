using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Shards.Runtime
{
    /// <summary>Frozen copy of the loadout the player entered a case with.</summary>
    public sealed class ShardLoadoutSnapshot
    {
        public ShardLoadoutSnapshot(IEnumerable<RuneShard> equipped, IEnumerable<ShardSynergy> activeSynergies)
        {
            Equipped = equipped != null ? new List<RuneShard>(equipped) : new List<RuneShard>();
            ActiveSynergies = activeSynergies != null ? new List<ShardSynergy>(activeSynergies) : new List<ShardSynergy>();
        }

        public IReadOnlyList<RuneShard> Equipped { get; }
        public IReadOnlyList<ShardSynergy> ActiveSynergies { get; }
        public bool IsEmpty => Equipped.Count == 0;
    }
}
