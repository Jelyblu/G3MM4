using System;
using System.Collections;
using System.Reflection;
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
            Assert.IsTrue(Matches(_shards.Shard("a", topic: "corporate-legal"), "corporate"));
            Assert.IsTrue(Matches(_shards.Shard("b", topic: "Corporate"), "corporate"));
            Assert.IsFalse(Matches(_shards.Shard("c", topic: "corporatex"), "corporate"));
        }

        [Test]
        public void Matches_FactionTag()
        {
            Assert.IsTrue(Matches(_shards.Shard("a", topic: "item", faction: "street"), "street"));
        }

        [Test]
        public void Resolve_ActivatesOnlyFromMinimumCount()
        {
            var one = ShardTestFactory.TypedArray(_shards.Shard("a", topic: "medical-tech"));
            var two = ShardTestFactory.TypedArray(
                _shards.Shard("b", topic: "medical-tech"), _shards.Shard("c", topic: "medical"));
            var synergies = Synergies(("syn_medical", "medical", 2));

            Assert.AreEqual(0, Resolve(one, synergies).Count);
            IList active = Resolve(two, synergies);
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual("syn_medical", SynergyType().GetProperty("SynergyId").GetValue(active[0]));
        }

        [Test]
        public void Resolve_EmptyTag_NeverActivates()
        {
            var shards = ShardTestFactory.TypedArray(_shards.Shard("a", topic: "street"));
            Assert.AreEqual(0, Resolve(shards, Synergies(("broken", "", 1))).Count);
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type ResolverType() => TestTypeLookup.Find("G3MM4.Gameplay.Shards.Runtime.ShardSynergyResolver");
        internal static Type SynergyType() => TestTypeLookup.Find("G3MM4.Gameplay.Shards.Data.ShardSynergy");

        private static bool Matches(object shard, string tag) =>
            (bool)ResolverType().GetMethod("Matches").Invoke(null, new[] { shard, tag });

        private static IList Resolve(Array shards, Array synergies) =>
            (IList)ResolverType().GetMethod("Resolve").Invoke(null, new object[] { shards, synergies });

        internal static Array Synergies(params (string id, string tag, int min)[] specs)
        {
            var arr = Array.CreateInstance(SynergyType(), specs.Length);
            for (int i = 0; i < specs.Length; i++)
                arr.SetValue(Activator.CreateInstance(SynergyType(),
                    specs[i].id, specs[i].tag, specs[i].min, specs[i].id, "hint for " + specs[i].id), i);
            return arr;
        }
    }
}
