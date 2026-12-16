using System.Collections.Generic;

namespace G3MM4.Shards
{
    /// <summary>
    /// Rules for G3MM4's language-module loadout (GDD §5.5): how much RAM she
    /// has, what each rarity costs, and which synergies exist.
    /// </summary>
    public interface IShardLoadoutConfig
    {
        int RamCapacity { get; }
        int CommonCost { get; }
        int RareCost { get; }
        int EpicCost { get; }
        IReadOnlyList<ShardSynergy> Synergies { get; }
    }
}
