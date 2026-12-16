using G3MM4.Shards;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>RAM rules of <c>ShardLoadout</c> (GDD §5.5).</summary>
    public class ShardLoadoutTests
    {
        private ShardTestFactory _shards;

        [SetUp] public void SetUp() => _shards = new ShardTestFactory();
        [TearDown] public void TearDown() => _shards.DestroyAll();

        [Test]
        public void Equip_WithinRam_AddsShardAndUsesItsCost()
        {
            var loadout = New(6);
            Assert.AreEqual(ShardEquipResult.Equipped, loadout.TryEquip(_shards.Shard("a")));
            Assert.AreEqual(ShardEquipResult.Equipped, loadout.TryEquip(_shards.Shard("b", "Rare")));
            Assert.AreEqual(ShardEquipResult.Equipped, loadout.TryEquip(_shards.Shard("c", "Epic")));

            Assert.AreEqual(6, loadout.UsedRam);
            Assert.AreEqual(0, loadout.FreeRam);
        }

        [Test]
        public void Equip_OverRam_IsRejected()
        {
            var loadout = New(3);
            loadout.TryEquip(_shards.Shard("rare", "Rare"));

            Assert.AreEqual(ShardEquipResult.NotEnoughRam, loadout.TryEquip(_shards.Shard("epic", "Epic")));
            Assert.AreEqual(2, loadout.UsedRam);
        }

        [Test]
        public void Equip_SameShardTwice_IsAlreadyEquipped()
        {
            var loadout = New(6);
            var shard = _shards.Shard("a");
            loadout.TryEquip(shard);

            Assert.AreEqual(ShardEquipResult.AlreadyEquipped, loadout.TryEquip(shard));
            Assert.AreEqual(1, loadout.UsedRam);
        }

        [Test]
        public void Equip_Null_ReturnsNoShard()
        {
            Assert.AreEqual(ShardEquipResult.NoShard, New(6).TryEquip(null));
        }

        [Test]
        public void Unequip_FreesRam()
        {
            var loadout = New(2);
            var shard = _shards.Shard("rare", "Rare");
            loadout.TryEquip(shard);

            bool removed = loadout.Unequip(shard);

            Assert.IsTrue(removed);
            Assert.AreEqual(2, loadout.FreeRam);
        }

        [Test]
        public void LoadFrom_KeepsWhatFits_AndCountsTheRest()
        {
            var loadout = New(3);
            var list = ShardTestFactory.TypedArray(
                _shards.Shard("a"), _shards.Shard("b", "Rare"), _shards.Shard("c", "Rare"), null);

            int rejected = loadout.LoadFrom(list);

            Assert.AreEqual(2, rejected);
            Assert.AreEqual(3, loadout.UsedRam);
            CollectionAssert.AreEqual(new[] { "a", "b" }, loadout.EquippedIds());
        }

        // Common 1, Rare 2, Epic 3 — the seeded defaults.
        private static ShardLoadout New(int ram) => new ShardLoadout(ram, 1, 2, 3);
    }
}
