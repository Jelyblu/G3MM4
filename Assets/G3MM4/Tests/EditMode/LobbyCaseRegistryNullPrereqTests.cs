using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Regression test for the null-prerequisite hardening: after the fix,
    /// a null entry inside <c>CaseData._prerequisites</c> is treated as an
    /// unsatisfied gate (Locked), NOT as "auto-completed". This prevents
    /// a broken asset from silently unlocking a case that shouldn't be
    /// reachable yet.
    /// </summary>
    public class LobbyCaseRegistryNullPrereqTests
    {
        private const int LOCKED = 0, AVAILABLE = 1;

        [Test]
        public void Evaluate_NullPrerequisite_IsLocked()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry();
            // Set case02.Prerequisites = [null] (simulates a missing asset ref).
            SetPrerequisites(case02, new object[] { null });
            var state = MakeFreshState();

            int result = Evaluate(registry, case02, state);
            Assert.AreEqual(LOCKED, result, "A null prerequisite must NOT be treated as satisfied.");
        }

        [Test]
        public void Evaluate_MixedRealAndNullPrerequisite_IsLocked()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry();
            SetPrerequisites(case02, new object[] { case01, null });
            var state = MakeFreshState();
            MarkCompleted(state, "case01", "metal_heart");

            int result = Evaluate(registry, case02, state);
            Assert.AreEqual(LOCKED, result, "Any null in prereqs must fail the gate, even when the real refs are satisfied.");
        }

        [Test]
        public void Evaluate_EmptyPrerequisites_IsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry();
            var state = MakeFreshState();
            int result = Evaluate(registry, case01, state);
            Assert.AreEqual(AVAILABLE, result, "Empty prereq array remains 'available' — only NULL entries are dangerous.");
        }

        // ── Reflection helpers ─────────────────────────────────────

        private static Type RegistryType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Data.LobbyCaseRegistry");
        private static Type CaseDataType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Cases.Data.CaseData");
        private static Type StateType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Data.LobbyState");

        private static object MakeFreshState() =>
            Activator.CreateInstance(StateType());

        private static void MarkCompleted(object state, string caseId, string endingId) =>
            StateType().GetMethod("MarkCompleted", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { caseId, endingId });

        private static int Evaluate(object registry, object caseData, object state) =>
            (int)RegistryType().GetMethod("Evaluate", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(registry, new object[] { caseData, state, "" });

        private static (object, UnityEngine.ScriptableObject, UnityEngine.ScriptableObject)
            MakeTwoCaseRegistry()
        {
            var registry = UnityEngine.ScriptableObject.CreateInstance(RegistryType());
            var case01 = MakeCaseData("case01");
            var case02 = MakeCaseData("case02");

            var entryType = RegistryType().Assembly.GetType("G3MM4.Gameplay.Lobby.Data.LobbyCaseEntry");
            var arr = Array.CreateInstance(entryType, 2);
            arr.SetValue(MakeEntry(entryType, case01), 0);
            arr.SetValue(MakeEntry(entryType, case02), 1);
            RegistryType().GetField("_cases", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(registry, arr);
            return (registry, case01, case02);
        }

        private static object MakeEntry(Type entryType, object caseData)
        {
            var e = Activator.CreateInstance(entryType);
            entryType.GetField("CaseData").SetValue(e, caseData);
            entryType.GetField("AlwaysAvailable").SetValue(e, false);
            return e;
        }

        private static UnityEngine.ScriptableObject MakeCaseData(string id)
        {
            var so = UnityEngine.ScriptableObject.CreateInstance(CaseDataType());
            CaseDataType().GetField("_caseId", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(so, id);
            return so;
        }

        private static void SetPrerequisites(object caseData, object[] prereqs)
        {
            var arr = Array.CreateInstance(CaseDataType(), prereqs.Length);
            for (int i = 0; i < prereqs.Length; i++) arr.SetValue(prereqs[i], i);
            CaseDataType().GetField("_prerequisites", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(caseData, arr);
        }
    }
}
