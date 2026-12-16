using System;
using System.Collections.Generic;
using G3MM4.Shards;

namespace G3MM4.Cases
{
    /// <summary>
    /// Shards discovered (and equipped) during the running case, keyed by rune id.
    /// Unity kept it as a MonoBehaviour next to the CaseController; it holds no
    /// scene state, so here the controller owns it as a plain object.
    /// </summary>
    public class RuneShardInventory
    {
        public event Action<IRuneShard> ShardDiscovered;

        private readonly Dictionary<string, IRuneShard> _discovered = new Dictionary<string, IRuneShard>();
        private readonly HashSet<string> _equipped = new HashSet<string>();

        public IReadOnlyCollection<IRuneShard> DiscoveredShards => _discovered.Values;
        public IReadOnlyCollection<string> EquippedShardIds => _equipped;

        public bool Discover(IRuneShard shard)
        {
            if (shard == null || string.IsNullOrWhiteSpace(shard.RuneId))
                return false;

            if (_discovered.ContainsKey(shard.RuneId))
                return false;

            _discovered.Add(shard.RuneId, shard);
            ShardDiscovered?.Invoke(shard);
            return true;
        }

        public bool IsDiscovered(IRuneShard shard)
        {
            return shard != null && shard.RuneId != null && _discovered.ContainsKey(shard.RuneId);
        }

        public bool Equip(IRuneShard shard)
        {
            if (!IsDiscovered(shard))
                return false;

            return _equipped.Add(shard.RuneId);
        }

        public bool Unequip(IRuneShard shard)
        {
            return shard != null && shard.RuneId != null && _equipped.Remove(shard.RuneId);
        }

        public void Clear()
        {
            _discovered.Clear();
            _equipped.Clear();
        }
    }
}
