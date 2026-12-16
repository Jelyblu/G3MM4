using System.Collections.Generic;
using System.Linq;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Shards
{
    /// <summary>
    /// Every shard in the game, so saved shard ids can be turned back into
    /// resources outside the case that owns them (the Lobby loadout needs this).
    /// </summary>
    [GlobalClass]
    public partial class RuneShardCatalog : Resource, IRuneShardCatalog
    {
        [Export] public Godot.Collections.Array<RuneShard> Shards { get; set; } = new();

        IReadOnlyList<IRuneShard> IRuneShardCatalog.Shards => Shards?.ToArray() ?? System.Array.Empty<RuneShard>();

        public RuneShard Find(string runeId) => (RuneShard)RuneShardLookup.Find(Shards, runeId);
    }
}
