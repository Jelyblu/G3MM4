using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>RAM rules of <c>ShardLoadout</c> (GDD §5.5), via reflection.</summary>
    public class ShardLoadoutTests
    {
        private ShardTestFactory _shards;

        [SetUp] public void SetUp() => _shards = new ShardTestFactory();
        [TearDown] public void TearDown() => _shards.DestroyAll();

        [Test]
        public void Equip_WithinRam_AddsShardAndUsesItsCost()
        {
            object loadout = New(6);
            Assert.AreEqual("Equipped", TryEquip(loadout, _shards.Shard("a")));
            Assert.AreEqual("Equipped", TryEquip(loadout, _shards.Shard("b", "Rare")));
            Assert.AreEqual("Equipped", TryEquip(loadout, _shards.Shard("c", "Epic")));

            Assert.AreEqual(6, Get<int>(loadout, "UsedRam"));
            Assert.AreEqual(0, Get<int>(loadout, "FreeRam"));
        }

        [Test]
        public void Equip_OverRam_IsRejected()
        {
            object loadout = New(3);
            TryEquip(loadout, _shards.Shard("rare", "Rare"));

            Assert.AreEqual("NotEnoughRam", TryEquip(loadout, _shards.Shard("epic", "Epic")));
            Assert.AreEqual(2, Get<int>(loadout, "UsedRam"));
        }

        [Test]
        public void Equip_SameShardTwice_IsAlreadyEquipped()
        {
            object loadout = New(6);
            object shard = _shards.Shard("a");
            TryEquip(loadout, shard);

            Assert.AreEqual("AlreadyEquipped", TryEquip(loadout, shard));
            Assert.AreEqual(1, Get<int>(loadout, "UsedRam"));
        }

        [Test]
        public void Equip_Null_ReturnsNoShard()
        {
            Assert.AreEqual("NoShard", TryEquip(New(6), null));
        }

        [Test]
        public void Unequip_FreesRam()
        {
            object loadout = New(2);
            object shard = _shards.Shard("rare", "Rare");
            TryEquip(loadout, shard);

            bool removed = (bool)Call(loadout, "Unequip", shard);

            Assert.IsTrue(removed);
            Assert.AreEqual(2, Get<int>(loadout, "FreeRam"));
        }

        [Test]
        public void LoadFrom_KeepsWhatFits_AndCountsTheRest()
        {
            object loadout = New(3);
            var list = ShardTestFactory.TypedArray(
                _shards.Shard("a"), _shards.Shard("b", "Rare"), _shards.Shard("c", "Rare"), null);

            int rejected = (int)Call(loadout, "LoadFrom", list);

            Assert.AreEqual(2, rejected);
            Assert.AreEqual(3, Get<int>(loadout, "UsedRam"));
            var ids = (System.Collections.IList)Call(loadout, "EquippedIds");
            CollectionAssert.AreEqual(new[] { "a", "b" }, ids);
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type LoadoutType() => TestTypeLookup.Find("G3MM4.Gameplay.Shards.Runtime.ShardLoadout");

        // Common 1, Rare 2, Epic 3 — the seeded defaults.
        private static object New(int ram) => Activator.CreateInstance(LoadoutType(), ram, 1, 2, 3);

        private static string TryEquip(object loadout, object shard) => Call(loadout, "TryEquip", shard).ToString();

        private static object Call(object target, string method, params object[] args)
        {
            MethodInfo m = LoadoutType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(m, $"ShardLoadout.{method} should exist.");
            return m.Invoke(target, args);
        }

        private static T Get<T>(object target, string property) =>
            (T)LoadoutType().GetProperty(property).GetValue(target);
    }
}
