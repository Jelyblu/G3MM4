using G3MM4.Interrogation;
using G3MM4.Shards;
using NUnit.Framework;
using NUnit.Framework.Legacy;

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
            Assert.AreEqual("", InterrogationLoadoutContext.Build(null));
        }

        [Test]
        public void EmptyLoadout_AddsNothing()
        {
            Assert.AreEqual("", InterrogationLoadoutContext.Build(
                new ShardLoadoutSnapshot(ShardTestFactory.TypedArray(), ShardSynergyResolverTests.Synergies())));
        }

        [Test]
        public void Loadout_ListsWords_AndActiveSynergyHints()
        {
            var shards = ShardTestFactory.TypedArray(
                _shards.Shard("case02_waiver", word: "WAIVER"), _shards.Shard("case02_hereby", word: "HEREBY"));
            string prompt = InterrogationLoadoutContext.Build(new ShardLoadoutSnapshot(
                shards, ShardSynergyResolverTests.Synergies(("syn_corporate", "corporate", 2))));

            StringAssert.Contains("installed language modules", prompt);
            StringAssert.Contains("- WAIVER", prompt);
            StringAssert.Contains("- HEREBY", prompt);
            StringAssert.Contains("Active module synergy: hint for syn_corporate", prompt);
        }
    }
}
