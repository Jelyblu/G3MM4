using G3MM4.Interrogation;
using G3MM4.Shards;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>What the loadout does to interrogation numbers (<c>InterrogationLoadoutEffects</c>).</summary>
    public class InterrogationLoadoutEffectsTests
    {
        private ShardTestFactory _shards;

        [SetUp] public void SetUp() => _shards = new ShardTestFactory();
        [TearDown] public void TearDown() => _shards.DestroyAll();

        [Test]
        public void NoLoadout_ChangesNothing()
        {
            var fx = new InterrogationLoadoutEffects(null, "Order of Cenit-Script");
            Assert.AreEqual(0f, fx.StartingBonus);
            Assert.AreEqual(-0.15f, fx.AdjustCooperationDelta(-0.15f), 1e-5f);
            Assert.AreEqual(0f, fx.CreditShardUsage("I need the room", 0.5f));
            Assert.AreEqual("", fx.StartMessage());
        }

        [Test]
        public void SynergyForNpcFaction_RaisesStart_AndSoftensLosses()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", topic: "hotel-tech"), _shards.Shard("booked", topic: "hotel-tech"));
            var fx = new InterrogationLoadoutEffects(new ShardLoadoutSnapshot(shards, HotelSynergy()), "order of cenit-script");

            Assert.AreEqual(0.10f, fx.StartingBonus, 1e-5f);
            Assert.AreEqual(-0.12f, fx.AdjustCooperationDelta(-0.15f), 1e-5f);
            Assert.AreEqual(0.15f, fx.AdjustCooperationDelta(0.15f), 1e-5f);
            StringAssert.Contains("Protocolo de hotel", fx.StartMessage());
        }

        [Test]
        public void SynergyForOtherFaction_DoesNothing()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", topic: "hotel-tech"), _shards.Shard("booked", topic: "hotel-tech"));
            var fx = new InterrogationLoadoutEffects(new ShardLoadoutSnapshot(shards, HotelSynergy()), "Meridian Health Corp");
            Assert.AreEqual(0f, fx.StartingBonus);
            Assert.AreEqual(-0.15f, fx.AdjustCooperationDelta(-0.15f), 1e-5f);
        }

        [Test]
        public void UsingEquippedWord_PaysByRarity_OncePerShard()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", word: "ROOM"),
                _shards.Shard("whereas", rarity: "Epic", word: "whereas"));
            var fx = new InterrogationLoadoutEffects(
                new ShardLoadoutSnapshot(shards, ShardSynergyResolverTests.Synergies()), "");

            Assert.AreEqual(0.03f + 0.08f, fx.CreditShardUsage("Whereas the room was booked...", 0.2f), 1e-5f);
            Assert.AreEqual(0f, fx.CreditShardUsage("The ROOM again, whereas you said no.", 0.2f));
        }

        [Test]
        public void NegativeTurn_EarnsNothing_AndKeepsWordForLater()
        {
            var shards = ShardTestFactory.TypedArray(_shards.Shard("waiver", rarity: "Rare", word: "waiver"));
            var fx = new InterrogationLoadoutEffects(
                new ShardLoadoutSnapshot(shards, ShardSynergyResolverTests.Synergies()), "");

            Assert.AreEqual(0f, fx.CreditShardUsage("give me the waiver now", -0.4f));
            Assert.AreEqual(0.05f, fx.CreditShardUsage("Could I read the waiver, please?", 0.3f), 1e-5f);
        }

        [Test]
        public void Mentions_WholeWordsOnly_AnySpacing()
        {
            var twoGlasses = _shards.Shard("two_glasses", word: "TWO GLASSES");
            var room = _shards.Shard("room", word: "ROOM");
            Assert.IsTrue(InterrogationLoadoutEffects.Mentions("I saw two   glasses.", twoGlasses));
            Assert.IsFalse(InterrogationLoadoutEffects.Mentions("The rooms are empty", room));
            Assert.IsFalse(InterrogationLoadoutEffects.Mentions("darkroom", room));
        }

        // Snapshot takes the synergies already active; this one names Aegis-7's faction.
        private static ShardSynergy[] HotelSynergy() => new[]
        {
            new ShardSynergy("syn_hotel", "hotel", 2, "Protocolo de hotel", "hint",
                new[] { "Order of Cenit-Script" }, 0.10f, 0.20f)
        };
    }
}
