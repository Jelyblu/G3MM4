using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Regression tests for <c>LobbyState.MarkCompleted</c>: the null/empty
    /// guard, null-ending normalization, and the parallel-list drift backfill
    /// that would otherwise overwrite other cases' endings. Ported from Unity.
    /// </summary>
    public class LobbyStateMarkCompletedTests
    {
        [Test]
        public void MarkCompleted_NullCaseId_Noop()
        {
            var state = new LobbyState();
            state.MarkCompleted(null, "any_ending");
            Assert.AreEqual(0, state.completedCaseIds.Count);
            Assert.AreEqual(0, state.selectedEndingIdsByCase.Count);
        }

        [Test]
        public void MarkCompleted_EmptyCaseId_Noop()
        {
            var state = new LobbyState();
            state.MarkCompleted("", "any_ending");
            Assert.AreEqual(0, state.completedCaseIds.Count);
        }

        [Test]
        public void MarkCompleted_NullEndingId_StoresEmptyString()
        {
            var state = new LobbyState();
            state.MarkCompleted("case01", null);
            Assert.AreEqual("", state.EndingFor("case01"));
        }

        [Test]
        public void MarkCompleted_DriftRepair_DoesNotOverwriteOtherEndings()
        {
            // Drifted state: two completed cases, one recorded ending.
            var state = new LobbyState();
            state.completedCaseIds.Add("case01");
            state.completedCaseIds.Add("case02");
            state.selectedEndingIdsByCase.Add("metal_heart");

            state.MarkCompleted("case02", "wire_the_loom");

            Assert.AreEqual("metal_heart", state.EndingFor("case01"),
                "MarkCompleted's drift-repair path must not overwrite case01's ending.");
            Assert.AreEqual("wire_the_loom", state.EndingFor("case02"));
        }

        [Test]
        public void MarkCompleted_NewCase_AfterDriftedState_FillsWithEmpty()
        {
            var state = new LobbyState();
            state.completedCaseIds.Add("case01");   // no matching ending: drift

            state.MarkCompleted("case02", "sterile_ledger");

            Assert.AreEqual(2, state.completedCaseIds.Count);
            Assert.AreEqual(2, state.selectedEndingIdsByCase.Count);
            Assert.AreEqual("", state.EndingFor("case01"),
                "Missing ending for case01 must remain empty — NOT be filled with case02's ending.");
            Assert.AreEqual("sterile_ledger", state.EndingFor("case02"));
        }
    }
}
