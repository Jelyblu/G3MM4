using System.Collections.Generic;

namespace G3MM4.Shards
{
    /// <summary>Frozen copy of the loadout the player entered a case with.</summary>
    public sealed class ShardLoadoutSnapshot
    {
        public ShardLoadoutSnapshot(IEnumerable<IRuneShard> equipped, IEnumerable<ShardSynergy> activeSynergies)
        {
            Equipped = equipped != null ? new List<IRuneShard>(equipped) : new List<IRuneShard>();
            ActiveSynergies = activeSynergies != null ? new List<ShardSynergy>(activeSynergies) : new List<ShardSynergy>();
        }

        public IReadOnlyList<IRuneShard> Equipped { get; }
        public IReadOnlyList<ShardSynergy> ActiveSynergies { get; }
        public bool IsEmpty => Equipped.Count == 0;
    }
}
