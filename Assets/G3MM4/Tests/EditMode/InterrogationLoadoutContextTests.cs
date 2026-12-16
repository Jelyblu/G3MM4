using System;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>Prompt lines for the Lobby loadout (<c>InterrogationLoadoutContext</c>).</summary>
    public class InterrogationLoadoutContextTests
    {
        private ShardTestFactory _shards;

        [SetUp] public void SetUp() => _shards = new ShardTestFactory();
        [TearDown] public void TearDown() => _shards.DestroyAll();

        [Test]
        public void NoLoadout_AddsNothing()
        {
            Assert.AreEqual("", Build(null));
        }

        [Test]
        public void EmptyLoadout_AddsNothing()
        {
            Assert.AreEqual("", Build(Snapshot(ShardTestFactory.TypedArray(), ShardSynergyResolverTests.Synergies())));
        }

        [Test]
        public void Loadout_ListsWords_AndActiveSynergyHints()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("case02_waiver", word: "WAIVER"), _shards.Shard("case02_hereby", word: "HEREBY"));
            string prompt = Build(Snapshot(shards, ShardSynergyResolverTests.Synergies(("syn_corporate", "corporate", 2))));

            StringAssert.Contains("installed language modules", prompt);
            StringAssert.Contains("- WAIVER", prompt);
            StringAssert.Contains("- HEREBY", prompt);
            StringAssert.Contains("Active module synergy: hint for syn_corporate", prompt);
        }

        private static object Snapshot(Array shards, Array synergies) =>
            Activator.CreateInstance(
                TestTypeLookup.Find("G3MM4.Gameplay.Shards.Runtime.ShardLoadoutSnapshot"), shards, synergies);

        private static string Build(object snapshot) =>
            (string)TestTypeLookup.Find("G3MM4.Gameplay.Interrogation.Runtime.InterrogationLoadoutContext")
                .GetMethod("Build").Invoke(null, new[] { snapshot });
    }
}
