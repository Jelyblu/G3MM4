using G3MM4.Cases;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests.Cases
{
    /// <summary>
    /// Behavior tests for <c>Room404UnlockGate.MatchesRequiredNpc</c>, plus
    /// the <c>IsUnlocked</c> path that Unity could not cover without a live
    /// CaseController: in Godot it reads the engine-free CaseRuntimeState.
    /// </summary>
    public class Room404UnlockGateTests
    {
        [Test]
        public void MatchesRequiredNpc_TrueWhenIdsMatchCaseInsensitive()
        {
            var gate = NewGate("aegis_7");
            Assert.IsTrue(gate.MatchesRequiredNpc(Npc("aegis_7")));
            Assert.IsTrue(gate.MatchesRequiredNpc(Npc("AEGIS_7")));
            Assert.IsTrue(gate.MatchesRequiredNpc(Npc("Aegis_7")));
        }

        [Test]
        public void MatchesRequiredNpc_FalseWhenIdsDiffer()
        {
            var gate = NewGate("aegis_7");
            Assert.IsFalse(gate.MatchesRequiredNpc(Npc("kaito")));
            Assert.IsFalse(gate.MatchesRequiredNpc(Npc("eidolon_404")));
        }

        [Test]
        public void MatchesRequiredNpc_FalseWhenNpcIsNull()
        {
            var gate = NewGate("aegis_7");
            Assert.IsFalse(gate.MatchesRequiredNpc(null));
        }

        [Test]
        public void MatchesRequiredNpc_TrueWhenGateHasEmptyRequiredId()
        {
            // Convention: empty _requiredNpcId means "any NPC counts as
            // a match" — for cases without a specific gatekeeper.
            var gate = NewGate("");
            Assert.IsTrue(gate.MatchesRequiredNpc(Npc("kaito")));
            Assert.IsTrue(gate.MatchesRequiredNpc(Npc("anyone")));
        }

        // ── IsUnlocked (new: needs no MonoBehaviour in Godot) ────────────

        [Test]
        public void IsUnlocked_FalseWithoutStartedCase_UnlessSessionFlag()
        {
            var gate = NewGate("aegis_7");
            Assert.IsFalse(gate.IsUnlocked(new CaseRuntimeState(), false));
            Assert.IsFalse(gate.IsUnlocked(null, false));
            Assert.IsTrue(gate.IsUnlocked(null, true));
        }

        [Test]
        public void IsUnlocked_TrueOnceRequiredNpcInterrogated()
        {
            var gate = NewGate("aegis_7");
            var state = StartedState();
            Assert.IsFalse(gate.IsUnlocked(state, false));
            state.MarkNpcInterrogated(Npc("AEGIS_7"));
            Assert.IsTrue(gate.IsUnlocked(state, false));
        }

        [Test]
        public void IsUnlocked_TrueAtDecisionObjective()
        {
            var gate = NewGate("aegis_7");
            var state = StartedState();
            state.CompleteCurrentObjective(); // scan → interrogate_other
            state.CompleteCurrentObjective(); // → decide
            Assert.AreEqual(CaseObjectiveType.MakeDecision, state.CurrentObjective.Type);
            Assert.IsTrue(gate.IsUnlocked(state, false));
        }

        [Test]
        public void IsUnlocked_TrueWhenNamedObjectiveCompleted()
        {
            var gate = new Room404UnlockGate("aegis_7", "scan");
            var state = StartedState();
            state.CompleteCurrentObjective();
            Assert.IsTrue(gate.IsUnlocked(state, false));
        }

        private static Room404UnlockGate NewGate(string requiredNpcId) =>
            new Room404UnlockGate(requiredNpcId, "interrogate_aegis");

        private static FakeNpcProfile Npc(string npcId) => new FakeNpcProfile { NpcId = npcId ?? "" };

        private static CaseRuntimeState StartedState()
        {
            var state = new CaseRuntimeState();
            state.Start(new FakeCaseData
            {
                Objectives = new[]
                {
                    new CaseObjective("scan", CaseObjectiveType.ScanShard, "Scan", ""),
                    new CaseObjective("interrogate_other", CaseObjectiveType.InterrogateNpc, "Talk", ""),
                    new CaseObjective("decide", CaseObjectiveType.MakeDecision, "Decide", ""),
                }
            });
            return state;
        }
    }
}
