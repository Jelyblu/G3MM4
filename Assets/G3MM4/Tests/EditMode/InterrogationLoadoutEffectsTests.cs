using System;
using System.Collections;
using NUnit.Framework;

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
            object fx = Effects(null, "Order of Cenit-Script");
            Assert.AreEqual(0f, Get(fx, "StartingBonus"));
            Assert.AreEqual(-0.15f, Adjust(fx, -0.15f), 1e-5f);
            Assert.AreEqual(0f, Credit(fx, "I need the room", 0.5f));
            Assert.AreEqual("", fx.GetType().GetMethod("StartMessage").Invoke(fx, null));
        }

        [Test]
        public void SynergyForNpcFaction_RaisesStart_AndSoftensLosses()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", topic: "hotel-tech"), _shards.Shard("booked", topic: "hotel-tech"));
            object fx = Effects(Snapshot(shards, HotelSynergy()), "order of cenit-script");

            Assert.AreEqual(0.10f, Get(fx, "StartingBonus"), 1e-5f);
            Assert.AreEqual(-0.12f, Adjust(fx, -0.15f), 1e-5f);
            Assert.AreEqual(0.15f, Adjust(fx, 0.15f), 1e-5f);
            StringAssert.Contains("Protocolo de hotel", (string)fx.GetType().GetMethod("StartMessage").Invoke(fx, null));
        }

        [Test]
        public void SynergyForOtherFaction_DoesNothing()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", topic: "hotel-tech"), _shards.Shard("booked", topic: "hotel-tech"));
            object fx = Effects(Snapshot(shards, HotelSynergy()), "Meridian Health Corp");
            Assert.AreEqual(0f, Get(fx, "StartingBonus"));
            Assert.AreEqual(-0.15f, Adjust(fx, -0.15f), 1e-5f);
        }

        [Test]
        public void UsingEquippedWord_PaysByRarity_OncePerShard()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("room", word: "ROOM"),
                _shards.Shard("whereas", rarity: "Epic", word: "whereas"));
            object fx = Effects(Snapshot(shards, ShardSynergyResolverTests.Synergies()), "");

            Assert.AreEqual(0.03f + 0.08f, Credit(fx, "Whereas the room was booked...", 0.2f), 1e-5f);
            Assert.AreEqual(0f, Credit(fx, "The ROOM again, whereas you said no.", 0.2f));
        }

        [Test]
        public void NegativeTurn_EarnsNothing_AndKeepsWordForLater()
        {
            var shards = ShardTestFactory.TypedArray(_shards.Shard("waiver", rarity: "Rare", word: "waiver"));
            object fx = Effects(Snapshot(shards, ShardSynergyResolverTests.Synergies()), "");

            Assert.AreEqual(0f, Credit(fx, "give me the waiver now", -0.4f));
            Assert.AreEqual(0.05f, Credit(fx, "Could I read the waiver, please?", 0.3f), 1e-5f);
        }

        [Test]
        public void Mentions_WholeWordsOnly_AnySpacing()
        {
            var type = EffectsType();
            object twoGlasses = _shards.Shard("two_glasses", word: "TWO GLASSES");
            object room = _shards.Shard("room", word: "ROOM");
            Assert.IsTrue((bool)type.GetMethod("Mentions").Invoke(null, new[] { "I saw two   glasses.", twoGlasses }));
            Assert.IsFalse((bool)type.GetMethod("Mentions").Invoke(null, new[] { "The rooms are empty", room }));
            Assert.IsFalse((bool)type.GetMethod("Mentions").Invoke(null, new[] { "darkroom", room }));
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type EffectsType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Interrogation.Runtime.InterrogationLoadoutEffects");

        private static object Effects(object snapshot, string faction) =>
            Activator.CreateInstance(EffectsType(), snapshot, faction);

        private static object Snapshot(Array shards, Array synergies) =>
            Activator.CreateInstance(
                TestTypeLookup.Find("G3MM4.Gameplay.Shards.Runtime.ShardLoadoutSnapshot"), shards, synergies);

        // Snapshot takes the synergies already active; this one names Aegis-7's faction.
        private static Array HotelSynergy()
        {
            var type = ShardSynergyResolverTests.SynergyType();
            var arr = Array.CreateInstance(type, 1);
            arr.SetValue(Activator.CreateInstance(type, "syn_hotel", "hotel", 2, "Protocolo de hotel", "hint",
                new[] { "Order of Cenit-Script" }, 0.10f, 0.20f), 0);
            return arr;
        }

        private static float Get(object fx, string property) => (float)fx.GetType().GetProperty(property).GetValue(fx);

        private static float Adjust(object fx, float delta) =>
            (float)fx.GetType().GetMethod("AdjustCooperationDelta").Invoke(fx, new object[] { delta });

        private static float Credit(object fx, string text, float tension) =>
            (float)fx.GetType().GetMethod("CreditShardUsage").Invoke(fx, new object[] { text, tension, null });
    }
}
