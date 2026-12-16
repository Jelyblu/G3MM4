using G3MM4.Cases;
using G3MM4.Detective;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Detective
{
    /// <summary>New in Godot: the collector reads Core state, so it can be tested without a scene.</summary>
    public class DetectiveContextCollectorTests
    {
        [Test]
        public void Collect_ReadsRunningObjectiveAndDecodedWords()
        {
            var caseData = new FakeCaseData
            {
                Title = "Votos", Briefing = "Vesper vanished.", Truth = "never sent",
                Objectives = new[] { new CaseObjective("scan", CaseObjectiveType.ScanShard, "Scan", "Find clues.") }
            };
            var state = new CaseRuntimeState();
            state.Start(caseData);
            var inventory = new RuneShardInventory();
            inventory.Discover(new FakeRuneShard { RuneId = "wine", AncestralWord = "WINE", BajoDialecto = "vino" });
            inventory.Discover(new FakeRuneShard { RuneId = "blank", AncestralWord = " " });

            var ctx = DetectiveContextCollector.Collect(caseData, state, inventory, null,
                DetectiveQuestionKind.Vocabulary, "¿Qué es WINE?", 2);

            Assert.AreEqual(DetectiveCommunicatorDefaults.Persona, ctx.Persona);
            Assert.AreEqual("Votos", ctx.CaseTitle);
            Assert.AreEqual("Vesper vanished.", ctx.Briefing);
            Assert.AreEqual("Scan", ctx.ObjectiveTitle);
            Assert.AreEqual("Find clues.", ctx.ObjectiveDescription);
            Assert.AreEqual(1, ctx.KnownWords.Count);
            Assert.AreEqual("vino", ctx.KnownWords[0].Meaning);
            StringAssert.DoesNotContain("never sent", DetectivePromptBuilder.BuildQuestion(ctx));
        }

        [Test]
        public void Collect_CompletedCaseHasNoObjective()
        {
            var caseData = new FakeCaseData
            {
                Objectives = new[] { new CaseObjective("only", CaseObjectiveType.Report, "Report", "x") }
            };
            var state = new CaseRuntimeState();
            state.Start(caseData);
            state.CompleteCurrentObjective();

            var ctx = DetectiveContextCollector.Collect(caseData, state, null, null, DetectiveQuestionKind.Free, "", 0);
            Assert.AreEqual("", ctx.ObjectiveTitle);
            Assert.AreEqual(0, ctx.KnownWords.Count);
        }
    }
}
