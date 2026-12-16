using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Shards.Runtime
{
    /// <summary>Decides which <see cref="ShardSynergy"/> entries an equipped set activates.</summary>
    public static class ShardSynergyResolver
    {
        public static List<ShardSynergy> Resolve(IEnumerable<RuneShard> equipped, IEnumerable<ShardSynergy> synergies)
        {
            var active = new List<ShardSynergy>();
            if (equipped == null || synergies == null) return active;

            foreach (var synergy in synergies)
                if (CountMatching(equipped, synergy.Tag) >= synergy.MinEquipped)
                    active.Add(synergy);
            return active;
        }

        public static int CountMatching(IEnumerable<RuneShard> shards, string tag)
        {
            if (shards == null || string.IsNullOrWhiteSpace(tag)) return 0;
            int count = 0;
            foreach (var shard in shards)
                if (Matches(shard, tag)) count++;
            return count;
        }

        // "corporate" matches "corporate", "corporate-legal" and "corporate-tech".
        public static bool Matches(RuneShard shard, string tag)
        {
            if (shard == null || string.IsNullOrWhiteSpace(tag)) return false;
            string wanted = tag.Trim();
            return TagMatches(shard.TopicTag, wanted) || TagMatches(shard.FactionTag, wanted);
        }

        private static bool TagMatches(string value, string wanted)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string v = value.Trim();
            return string.Equals(v, wanted, StringComparison.OrdinalIgnoreCase)
                || v.StartsWith(wanted + "-", StringComparison.OrdinalIgnoreCase);
        }
    }
}
