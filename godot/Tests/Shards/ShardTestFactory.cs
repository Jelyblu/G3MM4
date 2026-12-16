using System;
using G3MM4.Shards;
using G3MM4.Tests.Support;

namespace G3MM4.Tests
{
    /// <summary>
    /// Builds throwaway shards for loadout tests. Unity needed reflection and
    /// cleanup; here a plain fake is enough, so <see cref="DestroyAll"/> is a no-op
    /// kept for ported tests that still call it in TearDown.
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
