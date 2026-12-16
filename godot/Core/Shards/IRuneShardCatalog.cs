using System.Collections.Generic;

namespace G3MM4.Shards
{
    /// <summary>
    /// Every shard in the game, so saved shard ids can be turned back into
    /// shards outside the case that owns them (the Lobby loadout needs this).
    /// </summary>
    public interface IRuneShardCatalog
    {
        IReadOnlyList<IRuneShard> Shards { get; }
    }
}
