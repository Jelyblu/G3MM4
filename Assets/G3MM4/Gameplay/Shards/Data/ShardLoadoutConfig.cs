using G3MM4.Gameplay.Shards.Runtime;
using UnityEngine;

namespace G3MM4.Gameplay.Shards.Data
{
    /// <summary>
    /// Rules for G3MM4's language-module loadout (GDD §5.5): how much RAM she
    /// has, what each rarity costs, and which synergies exist.
    /// </summary>
    [CreateAssetMenu(fileName = "ShardLoadoutConfig", menuName = "G3MM4/Data/Shard Loadout Config")]
    public class ShardLoadoutConfig : ScriptableObject
    {
        [Header("RAM")]
        [Min(1)]
        [SerializeField] private int _ramCapacity = 6;
        [Min(0)]
        [SerializeField] private int _commonCost = 1;
        [Min(0)]
        [SerializeField] private int _rareCost = 2;
        [Min(0)]
        [SerializeField] private int _epicCost = 3;

        [Header("Synergies")]
        [SerializeField] private ShardSynergy[] _synergies;

        public int RamCapacity => _ramCapacity;
        public ShardSynergy[] Synergies => _synergies ?? new ShardSynergy[0];

        public ShardLoadout CreateLoadout() =>
            new ShardLoadout(_ramCapacity, _commonCost, _rareCost, _epicCost);
    }
}
