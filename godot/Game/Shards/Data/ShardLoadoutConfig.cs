using System.Collections.Generic;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Shards
{
    /// <summary>
    /// Rules for G3MM4's language-module loadout (GDD §5.5): how much RAM she
    /// has, what each rarity costs, and which synergies exist.
    /// </summary>
    [GlobalClass]
    public partial class ShardLoadoutConfig : Resource, IShardLoadoutConfig
    {
        [ExportGroup("RAM")]
        [Export(PropertyHint.Range, "1,32,1,or_greater")] public int RamCapacity { get; set; } = 6;
        [Export(PropertyHint.Range, "0,10,1,or_greater")] public int CommonCost { get; set; } = 1;
        [Export(PropertyHint.Range, "0,10,1,or_greater")] public int RareCost { get; set; } = 2;
        [Export(PropertyHint.Range, "0,10,1,or_greater")] public int EpicCost { get; set; } = 3;

        [ExportGroup("Synergies")]
        [Export] public Godot.Collections.Array<ShardSynergyData> Synergies { get; set; } = new();

        IReadOnlyList<ShardSynergy> IShardLoadoutConfig.Synergies
        {
            get
            {
                var list = new List<ShardSynergy>();
                if (Synergies != null)
                    foreach (var s in Synergies)
                        list.Add(s != null ? s.ToSynergy() : default);
                return list;
            }
        }

        public ShardLoadout CreateLoadout() => ShardLoadoutFactory.CreateLoadout(this);
    }
}
