using System;
using System.Collections.Generic;

namespace G3MM4.Shards
{
    public static class RuneShardLookup
    {
        /// <summary>First non-null shard whose id matches exactly (ordinal), or null.</summary>
        public static IRuneShard Find(IEnumerable<IRuneShard> shards, string runeId)
        {
            if (string.IsNullOrEmpty(runeId) || shards == null) return null;
            foreach (var shard in shards)
                if (shard != null && string.Equals(shard.RuneId, runeId, StringComparison.Ordinal))
                    return shard;
            return null;
        }

        public static IRuneShard Find(this IRuneShardCatalog catalog, string runeId) =>
            catalog == null ? null : Find(catalog.Shards, runeId);
    }
}
