using System.Collections.Generic;

namespace G3MM4.Shards
{
    public enum ShardEquipResult
    {
        Equipped,
        AlreadyEquipped,
        NotEnoughRam,
        NoShard
    }

    /// <summary>
    /// The shards G3MM4 has installed, limited by RAM. Each shard costs RAM
    /// by rarity. Plain class so the rules stay testable without a scene.
    /// </summary>
    public sealed class ShardLoadout
    {
        private readonly List<IRuneShard> _equipped = new List<IRuneShard>();
        private readonly int _commonCost;
        private readonly int _rareCost;
        private readonly int _epicCost;

        public ShardLoadout(int ramCapacity, int commonCost, int rareCost, int epicCost)
        {
            RamCapacity = ramCapacity < 0 ? 0 : ramCapacity;
            _commonCost = commonCost;
            _rareCost = rareCost;
            _epicCost = epicCost;
        }

        public int RamCapacity { get; }
        public IReadOnlyList<IRuneShard> Equipped => _equipped;

        public int UsedRam
        {
            get
            {
                int used = 0;
                foreach (var shard in _equipped) used += CostOf(shard);
                return used;
            }
        }

        public int FreeRam => RamCapacity - UsedRam;

        public int CostOf(IRuneShard shard)
        {
            if (shard == null) return 0;
            switch (shard.Rarity)
            {
                case RuneShardRarity.Rare: return _rareCost;
                case RuneShardRarity.Epic: return _epicCost;
                default: return _commonCost;
            }
        }

        public bool IsEquipped(IRuneShard shard) => shard != null && _equipped.Contains(shard);

        public bool CanEquip(IRuneShard shard) =>
            shard != null && !IsEquipped(shard) && CostOf(shard) <= FreeRam;

        public ShardEquipResult TryEquip(IRuneShard shard)
        {
            if (shard == null) return ShardEquipResult.NoShard;
            if (IsEquipped(shard)) return ShardEquipResult.AlreadyEquipped;
            if (CostOf(shard) > FreeRam) return ShardEquipResult.NotEnoughRam;
            _equipped.Add(shard);
            return ShardEquipResult.Equipped;
        }

        public bool Unequip(IRuneShard shard) => shard != null && _equipped.Remove(shard);

        public void Clear() => _equipped.Clear();

        /// <summary>Replaces the loadout in order. Returns how many shards did not fit or were invalid.</summary>
        public int LoadFrom(IEnumerable<IRuneShard> shards)
        {
            Clear();
            int rejected = 0;
            if (shards == null) return 0;
            foreach (var shard in shards)
                if (TryEquip(shard) != ShardEquipResult.Equipped) rejected++;
            return rejected;
        }

        public List<string> EquippedIds()
        {
            var ids = new List<string>(_equipped.Count);
            foreach (var shard in _equipped) ids.Add(shard.RuneId);
            return ids;
        }
    }
}
