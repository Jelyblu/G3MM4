using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    public class RuneShardInventory : MonoBehaviour
    {
        public event Action<RuneShard> ShardDiscovered;

        private readonly Dictionary<string, RuneShard> _discovered = new Dictionary<string, RuneShard>();
        private readonly HashSet<string> _equipped = new HashSet<string>();

        public IReadOnlyCollection<RuneShard> DiscoveredShards => _discovered.Values;
        public IReadOnlyCollection<string> EquippedShardIds => _equipped;

        public bool Discover(RuneShard shard)
        {
            if (shard == null || string.IsNullOrWhiteSpace(shard.RuneId))
                return false;

            if (_discovered.ContainsKey(shard.RuneId))
                return false;

            _discovered.Add(shard.RuneId, shard);
            ShardDiscovered?.Invoke(shard);
            return true;
        }

        public bool IsDiscovered(RuneShard shard)
        {
            return shard != null && _discovered.ContainsKey(shard.RuneId);
        }

        public bool Equip(RuneShard shard)
        {
            if (!IsDiscovered(shard))
                return false;

            return _equipped.Add(shard.RuneId);
        }

        public bool Unequip(RuneShard shard)
        {
            return shard != null && _equipped.Remove(shard.RuneId);
        }

        public void Clear()
        {
            _discovered.Clear();
            _equipped.Clear();
        }
    }
}
