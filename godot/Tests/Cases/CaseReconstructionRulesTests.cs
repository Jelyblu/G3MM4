using System.Collections.Generic;
using G3MM4.Cases;
using G3MM4.Reconstruction;
using G3MM4.Shards;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests.Cases
{
    /// <summary>New in Godot: the CaseReconstructionBinder decisions, moved to Core.</summary>
    public class CaseReconstructionRulesTests
    {
        private sealed class FakePuzzle : IReconstructionPuzzle
        {
            public string PuzzleId { get; set; } = "p";
            public string Title => "";
            public string Instruction => "";
            public string TargetSentence => "Solace removed the module.";
            public IReadOnlyList<string> AcceptedVariants => new string[0];
            public IReadOnlyList<string> TrapWords => new string[0];
            public bool KeepFirstWordCase => true;
            public string GrammarTag => "";
            public float TimeLimitSeconds => 0f;
            public int MaxAttempts => 0;
            public string SuccessText => "";
            public IReadOnlyList<IRuneShard> RelatedShards => new IRuneShard[0];
            public string[] AcceptedSentences() => new[] { TargetSentence };
        }

        private static readonly FakePuzzle Extraction = new FakePuzzle { PuzzleId = "extraction" };

        private static CaseRuntimeState StartedAt(int objectiveIndex)
        {
            var state = new CaseRuntimeState();
            state.Start(new FakeCaseData
            {
                Title = "Case",
                Objectives = new[]
                {
                    new CaseObjective("interrogate", CaseObjectiveType.InterrogateNpc, "Talk", ""),
                    new CaseObjective("reconstruct", CaseObjectiveType.ReconstructScene, "Rebuild", "", Extraction),
                    new CaseObjective("decide", CaseObjectiveType.MakeDecision, "Decide", ""),
                },
                Endings = new[] { new CaseEnding("a", "A", "") },
            });
            for (int i = 0; i < objectiveIndex; i++) state.CompleteCurrentObjective();
            return state;
        }

        [Test]
        public void IsReconstructionCurrent_OnlyOnReconstructSceneWhileRunning()
        {
            Assert.IsFalse(CaseReconstructionRules.IsReconstructionCurrent(null));
            Assert.IsFalse(CaseReconstructionRules.IsReconstructionCurrent(new CaseRuntimeState()));
            Assert.IsFalse(CaseReconstructionRules.IsReconstructionCurrent(StartedAt(0)));
            Assert.IsTrue(CaseReconstructionRules.IsReconstructionCurrent(StartedAt(1)));
            Assert.IsFalse(CaseReconstructionRules.IsReconstructionCurrent(StartedAt(2)));
        }

        [Test]
        public void IsReconstructionCurrent_FalseOnceCompleted()
        {
            var state = StartedAt(3);
            Assert.IsTrue(state.IsCompleted);
            Assert.IsFalse(CaseReconstructionRules.IsReconstructionCurrent(state));
        }

        [Test]
        public void ShouldOpenOnObjective_NeedsFlagAndType()
        {
            var reconstruct = new CaseObjective("r", CaseObjectiveType.ReconstructScene, "", "", Extraction);
            var decide = new CaseObjective("d", CaseObjectiveType.MakeDecision, "", "");
            Assert.IsTrue(CaseReconstructionRules.ShouldOpenOnObjective(true, reconstruct));
            Assert.IsFalse(CaseReconstructionRules.ShouldOpenOnObjective(false, reconstruct));
            Assert.IsFalse(CaseReconstructionRules.ShouldOpenOnObjective(true, decide));
        }

        [Test]
        public void ShouldShowReopen_OnlyWhilePanelClosed()
        {
            var state = StartedAt(1);
            Assert.IsTrue(CaseReconstructionRules.ShouldShowReopen(state, hasPanel: true, panelOpen: false));
            Assert.IsFalse(CaseReconstructionRules.ShouldShowReopen(state, hasPanel: true, panelOpen: true));
            Assert.IsFalse(CaseReconstructionRules.ShouldShowReopen(state, hasPanel: false, panelOpen: false));
            Assert.IsFalse(CaseReconstructionRules.ShouldShowReopen(StartedAt(2), hasPanel: true, panelOpen: false));
        }

        [Test]
        public void ShouldCompleteOnSuccess_OnlyForTheCurrentPuzzle()
        {
            var state = StartedAt(1);
            Assert.IsTrue(CaseReconstructionRules.ShouldCompleteOnSuccess(true, state, Extraction));
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(true, state, new FakePuzzle()));
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(false, state, Extraction));
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(true, null, Extraction));
        }

        [Test]
        public void ShouldCompleteOnSuccess_IgnoresOtherObjectivesAndFinishedCases()
        {
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(true, StartedAt(0), Extraction));
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(true, StartedAt(3), Extraction));
            Assert.IsFalse(CaseReconstructionRules.ShouldCompleteOnSuccess(true, new CaseRuntimeState(), Extraction));
        }
    }
}
