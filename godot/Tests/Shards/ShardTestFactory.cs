using System;
using G3MM4.Shards;
using G3MM4.Tests.Support;

namespace G3MM4.Tests
{
    /// <summary>
    /// Builds throwaway shards for loadout tests. A plain fake needs no cleanup,
    /// so <see cref="DestroyAll"/> is a no-op for the tests that call it in TearDown.
    /// </summary>
    internal sealed class ShardTestFactory
    {
        public IRuneShard Shard(string id, string rarity = "Common", string topic = "", string faction = "", string word = null) =>
            new FakeRuneShard
            {
                RuneId = id,
                DisplayName = id,
                AncestralWord = word ?? id.ToUpperInvariant(),
                TopicTag = topic,
                FactionTag = faction,
                Rarity = Enum.Parse<RuneShardRarity>(rarity),
            };

        public void DestroyAll() { }

        public static IRuneShard[] TypedArray(params IRuneShard[] shards) => shards;
    }
}
