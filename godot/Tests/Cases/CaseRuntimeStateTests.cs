using G3MM4.Cases;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Cases
{
    /// <summary>New in Godot: CaseRuntimeState and RuneShardInventory are engine-free now.</summary>
    public class CaseRuntimeStateTests
    {
        private static FakeCaseData TwoObjectiveCase() => new FakeCaseData
        {
            Title = "Case",
            Objectives = new[]
            {
                new CaseObjective("brief", CaseObjectiveType.Briefing, "Listen", ""),
                new CaseObjective("", CaseObjectiveType.Report, "Report", ""),
            },
            Endings = new[] { new CaseEnding("expose", "Expose", "") },
        };

        [Test]
        public void NotStarted_CurrentObjectiveIsDefault()
        {
            var state = new CaseRuntimeState();
            Assert.IsFalse(state.IsStarted);
            Assert.IsNull(state.CurrentObjective.ObjectiveId);
        }

        [Test]
        public void CompleteCurrentObjective_AdvancesThenCompletes()
        {
            var state = new CaseRuntimeState();
            state.Start(TwoObjectiveCase());
            Assert.AreEqual("brief", state.CurrentObjective.ObjectiveId);

            state.CompleteCurrentObjective();
            Assert.AreEqual(1, state.CurrentObjectiveIndex);
            Assert.IsFalse(state.IsCompleted);

            state.CompleteCurrentObjective();
            Assert.IsTrue(state.IsCompleted);
            // A blank id is completed but not recorded.
            CollectionAssert.AreEquivalent(new[] { "brief" }, state.CompletedObjectiveIds);
            Assert.AreEqual(CaseObjectiveType.Report, state.CurrentObjective.Type);
        }

        [Test]
        public void Start_ResetsProgress()
        {
            var state = new CaseRuntimeState();
            state.Start(TwoObjectiveCase());
            state.DiscoverShard(new FakeRuneShard { RuneId = "wine" });
            state.MarkNpcInterrogated(new FakeNpcProfile { NpcId = "aegis" });
            state.SelectEnding(new CaseEnding("expose", "Expose", ""));
            state.CompleteCurrentObjective();

            state.Start(TwoObjectiveCase());
            Assert.AreEqual(0, state.CurrentObjectiveIndex);
            Assert.AreEqual("", state.SelectedEndingId);
            Assert.IsEmpty(state.DiscoveredShardIds);
            Assert.IsEmpty(state.InterrogatedNpcIds);
            Assert.IsEmpty(state.CompletedObjectiveIds);
        }

        [Test]
        public void DiscoverShard_RejectsBlankIdsAndDuplicates()
        {
            var state = new CaseRuntimeState();
            state.Start(TwoObjectiveCase());
            Assert.IsFalse(state.DiscoverShard(null));
            Assert.IsFalse(state.DiscoverShard(new FakeRuneShard { RuneId = " " }));
            Assert.IsTrue(state.DiscoverShard(new FakeRuneShard { RuneId = "wine" }));
            Assert.IsFalse(state.DiscoverShard(new FakeRuneShard { RuneId = "wine" }));
            Assert.IsTrue(state.HasDiscovered(new FakeRuneShard { RuneId = "wine" }));
        }

        [Test]
        public void Inventory_DiscoverRaisesOnceAndEquipNeedsDiscovery()
        {
            var inventory = new RuneShardInventory();
            var wine = new FakeRuneShard { RuneId = "wine" };
            int raised = 0;
            inventory.ShardDiscovered += _ => raised++;

            Assert.IsFalse(inventory.Equip(wine));
            Assert.IsTrue(inventory.Discover(wine));
            Assert.IsFalse(inventory.Discover(new FakeRuneShard { RuneId = "wine" }));
            Assert.AreEqual(1, raised);
            Assert.IsTrue(inventory.Equip(wine));
            Assert.IsTrue(inventory.Unequip(wine));

            inventory.Clear();
            Assert.IsFalse(inventory.IsDiscovered(wine));
            Assert.IsEmpty(inventory.DiscoveredShards);
        }
    }
}
