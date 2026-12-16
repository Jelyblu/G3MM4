using G3MM4.Cases;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Cases
{
    /// <summary>New in Godot: the Room 404 texts no longer need a CaseController to be tested.</summary>
    public class Room404TextBuilderTests
    {
        [Test]
        public void BuildObjective_WithoutCase_AsksToRecoverContext()
        {
            Assert.AreEqual("Objective: recover the active case context.",
                Room404TextBuilder.BuildObjective(new CaseRuntimeState(), false));
        }

        [Test]
        public void BuildObjective_DecisionWaitsForEidolon()
        {
            var state = new CaseRuntimeState();
            state.Start(new FakeCaseData
            {
                Objectives = new[] { new CaseObjective("decide", CaseObjectiveType.MakeDecision, "Decide", "Choose.") }
            });
            Assert.AreEqual("Objective: talk to Eidolon-404 before deciding Vesper's fate.",
                Room404TextBuilder.BuildObjective(state, false));
            Assert.AreEqual("Objective: Decide\nChoose.", Room404TextBuilder.BuildObjective(state, true));
        }

        [Test]
        public void BuildContext_ListsShardsAndCompletedObjectives()
        {
            var caseData = new FakeCaseData
            {
                Title = "Votos de Cristal",
                Objectives = new[]
                {
                    new CaseObjective("scan", CaseObjectiveType.ScanShard, "Scan", ""),
                    new CaseObjective("decide", CaseObjectiveType.MakeDecision, "Decide", ""),
                }
            };
            var state = new CaseRuntimeState();
            state.Start(caseData);
            state.CompleteCurrentObjective();
            var inventory = new RuneShardInventory();
            inventory.Discover(new FakeRuneShard { RuneId = "wine", AncestralWord = "WINE" });
            inventory.Discover(new FakeRuneShard { RuneId = "room", AncestralWord = "ROOM" });

            Assert.AreEqual(
                "Votos de Cristal\n" +
                "Silas suspects Vesper. The room evidence points to a private companion link.\n" +
                "\n" +
                "Discovered shards: WINE, ROOM\n" +
                "Completed objectives: scan\n" +
                "Final decision locked until Eidolon-404 has spoken.\n",
                Room404TextBuilder.BuildContext(state, inventory, caseData, false));
        }

        [Test]
        public void BuildTruth_RevealsOnlyAfterEidolon()
        {
            var caseData = new FakeCaseData { Truth = "secret" };
            StringAssert.StartsWith("A private companion link", Room404TextBuilder.BuildTruth(caseData, false));
            StringAssert.Contains("Eidolon-404, an illegal companion AI", Room404TextBuilder.BuildTruth(caseData, true));
            Assert.AreEqual("No active case truth is available.", Room404TextBuilder.BuildTruth(null, true));
        }
    }
}
