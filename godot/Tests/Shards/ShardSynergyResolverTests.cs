using G3MM4.Shards;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>Which synergies an equipped set activates (<c>ShardSynergyResolver</c>).</summary>
    public class ShardSynergyResolverTests
    {
        private ShardTestFactory _shards;

        [SetUp] public void SetUp() => _shards = new ShardTestFactory();
        [TearDown] public void TearDown() => _shards.DestroyAll();

        [Test]
        public void Matches_TopicPrefix_ButNotLongerWord()
        {
            Assert.IsTrue(ShardSynergyResolver.Matches(_shards.Shard("a", topic: "corporate-legal"), "corporate"));
            Assert.IsTrue(ShardSynergyResolver.Matches(_shards.Shard("b", topic: "Corporate"), "corporate"));
            Assert.IsFalse(ShardSynergyResolver.Matches(_shards.Shard("c", topic: "corporatex"), "corporate"));
        }

        [Test]
        public void Matches_FactionTag()
        {
            Assert.IsTrue(ShardSynergyResolver.Matches(_shards.Shard("a", topic: "item", faction: "street"), "street"));
        }

        [Test]
        public void Resolve_ActivatesOnlyFromMinimumCount()
        {
            var one = ShardTestFactory.TypedArray(_shards.Shard("a", topic: "medical-tech"));
            var two = ShardTestFactory.TypedArray(
                _shards.Shard("b", topic: "medical-tech"), _shards.Shard("c", topic: "medical"));
            var synergies = Synergies(("syn_medical", "medical", 2));

            Assert.AreEqual(0, ShardSynergyResolver.Resolve(one, synergies).Count);
            var active = ShardSynergyResolver.Resolve(two, synergies);
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual("syn_medical", active[0].SynergyId);
        }

        [Test]
        public void Resolve_EmptyTag_NeverActivates()
        {
            var shards = ShardTestFactory.TypedArray(_shards.Shard("a", topic: "street"));
            Assert.AreEqual(0, ShardSynergyResolver.Resolve(shards, Synergies(("broken", "", 1))).Count);
        }

        internal static ShardSynergy[] Synergies(params (string id, string tag, int min)[] specs)
        {
            var arr = new ShardSynergy[specs.Length];
            for (int i = 0; i < specs.Length; i++)
                arr[i] = new ShardSynergy(specs[i].id, specs[i].tag, specs[i].min, specs[i].id, "hint for " + specs[i].id);
            return arr;
        }
    }
}
