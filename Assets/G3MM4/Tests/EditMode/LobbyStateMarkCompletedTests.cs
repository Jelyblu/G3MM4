using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Regression tests for <c>LobbyState.MarkCompleted</c> — covers the
    /// null/empty-input guard, the null-endingId normalization, and the
    /// parallel-list-drift backfill that would otherwise overwrite other
    /// cases' recorded endings with the current call's endingId.
    /// </summary>
    public class LobbyStateMarkCompletedTests
    {
        [Test]
        public void MarkCompleted_NullCaseId_Noop()
        {
            object state = New();
            MarkCompleted(state, null, "any_ending");
            Assert.AreEqual(0, GetList(state, "completedCaseIds").Count);
            Assert.AreEqual(0, GetList(state, "selectedEndingIdsByCase").Count);
        }

        [Test]
        public void MarkCompleted_EmptyCaseId_Noop()
        {
            object state = New();
            MarkCompleted(state, "", "any_ending");
            Assert.AreEqual(0, GetList(state, "completedCaseIds").Count);
        }

        [Test]
        public void MarkCompleted_NullEndingId_StoresEmptyString()
        {
            object state = New();
            MarkCompleted(state, "case01", null);
            Assert.AreEqual("", EndingFor(state, "case01"));
        }

        [Test]
        public void MarkCompleted_DriftRepair_DoesNotOverwriteOtherEndings()
        {
            // Simulate a drifted state: completedCaseIds has 2 entries but
            // selectedEndingIdsByCase only has 1. Under the OLD code, calling
            // MarkCompleted("case02", "wire_the_loom") would overwrite
            // case01's ending with "wire_the_loom" via the padding branch.
            object state = New();
            var completed = GetList(state, "completedCaseIds");
            var endings = GetList(state, "selectedEndingIdsByCase");
            completed.Add("case01");
            completed.Add("case02");
            endings.Add("metal_heart");
            // NOTE: endings deliberately has only 1 entry — the drift.

            MarkCompleted(state, "case02", "wire_the_loom");

            Assert.AreEqual("metal_heart",  EndingFor(state, "case01"),
                "MarkCompleted's drift-repair path must not overwrite case01's ending.");
            Assert.AreEqual("wire_the_loom", EndingFor(state, "case02"));
        }

        [Test]
        public void MarkCompleted_NewCase_AfterDriftedState_FillsWithEmpty()
        {
            object state = New();
            var completed = GetList(state, "completedCaseIds");
            completed.Add("case01");   // no matching ending — drift
            // endings list is empty (0 entries), completedCaseIds is 1

            MarkCompleted(state, "case02", "sterile_ledger");

            // After the call: 2 completed cases, 2 endings. case01 gets "" (unrecovered).
            Assert.AreEqual(2, GetList(state, "completedCaseIds").Count);
            Assert.AreEqual(2, GetList(state, "selectedEndingIdsByCase").Count);
            Assert.AreEqual("", EndingFor(state, "case01"),
                "Missing ending for case01 must remain empty — NOT be filled with case02's ending.");
            Assert.AreEqual("sterile_ledger", EndingFor(state, "case02"));
        }

        // ── Reflection helpers (identical to LobbyStateTests) ───────────

        private static Type StateType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Data.LobbyState");
        private static object New() => Activator.CreateInstance(StateType());
        private static System.Collections.IList GetList(object state, string field) =>
            (System.Collections.IList)StateType().GetField(field).GetValue(state);
        private static void MarkCompleted(object state, string caseId, string endingId) =>
            StateType().GetMethod("MarkCompleted", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { caseId, endingId });
        private static string EndingFor(object state, string caseId) =>
            (string)StateType().GetMethod("EndingFor", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { caseId });
    }
}
