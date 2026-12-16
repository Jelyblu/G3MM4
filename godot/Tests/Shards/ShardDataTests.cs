using G3MM4.Shards;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>Catalog lookup and the clamps the Unity <c>ShardSynergy</c> getters applied.</summary>
    public class ShardDataTests
    {
        private readonly ShardTestFactory _factory = new();

        [Test]
        public void Find_MatchesIdExactly_SkippingNulls()
        {
            var shards = new[] { null, _factory.Shard("case01_room"), _factory.Shard("Case01_Wine") };
            Assert.AreSame(shards[1], RuneShardLookup.Find(shards, "case01_room"));
            Assert.IsNull(RuneShardLookup.Find(shards, "case01_wine"), "Lookup is ordinal, not case-insensitive.");
            Assert.IsNull(RuneShardLookup.Find(shards, ""));
        }

        [Test]
        public void Synergy_ClampsItsNumbers()
        {
            var s = new ShardSynergy("id", "tag", 0, "t", "h", new[] { "x" }, 0.9f, -1f);
            Assert.AreEqual(1, s.MinEquipped);
            Assert.AreEqual(ShardSynergy.MaxStartingBonus, s.StartingCooperationBonus);
            Assert.AreEqual(0f, s.PenaltyReduction);
            Assert.IsTrue(s.HasInterrogationEffect);
        }

        [Test]
        public void Synergy_HelpsWithFaction_TrimmedAndCaseInsensitive()
        {
            var s = new ShardSynergy("id", "tag", 1, "t", "h", new[] { " Substrate " }, 0f, 0.1f);
            Assert.IsTrue(s.HelpsWithFaction("substrate"));
            Assert.IsFalse(s.HelpsWithFaction(" "));
            Assert.IsFalse(default(ShardSynergy).HelpsWithFaction("substrate"));
        }
    }
}
