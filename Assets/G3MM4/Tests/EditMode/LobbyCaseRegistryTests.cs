using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>LobbyCaseRegistry.Evaluate</c> and
    /// <c>DescribeMissingPrerequisites</c>. Uses reflection to avoid a
    /// runtime asmdef dependency, and creates ScriptableObject instances
    /// in-memory via <see cref="TestScriptableObjectFactory"/>.
    /// </summary>
    public class LobbyCaseRegistryTests
    {
        // ── CaseAvailability enum values (must match Data/CaseAvailability.cs) ──
        private const int LOCKED = 0, AVAILABLE = 1, IN_PROGRESS = 2, COMPLETED = 3;

        [Test]
        public void Evaluate_NoPrerequisites_IsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = MakeFreshState();

            int result = Evaluate(registry, case01, state, currentCaseId: "");
            Assert.AreEqual(AVAILABLE, result);
        }

        [Test]
        public void Evaluate_AlwaysAvailableOverride_UnlocksEvenWithoutPrereqs()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: true);
            // Give case02 a prerequisite of case01 but set case02 AlwaysAvailable=true via reflection.
            SetPrerequisites(case02, new[] { case01 });
            SetRegistryEntryAlwaysAvailable(registry, index: 1, value: true);
            var state = MakeFreshState();

            int result = Evaluate(registry, case02, state, currentCaseId: "");
            Assert.AreEqual(AVAILABLE, result, "AlwaysAvailable=true should override prerequisite gating.");
        }

        [Test]
        public void Evaluate_MissingPrerequisite_IsLocked()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            SetPrerequisites(case02, new[] { case01 });
            var state = MakeFreshState();

            int result = Evaluate(registry, case02, state, currentCaseId: "");
            Assert.AreEqual(LOCKED, result);
        }

        [Test]
        public void Evaluate_PrerequisiteCompleted_UnlocksCase()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            SetPrerequisites(case02, new[] { case01 });
            var state = MakeFreshState();
            MarkCompleted(state, "case01", "metal_heart");

            int result = Evaluate(registry, case02, state, currentCaseId: "");
            Assert.AreEqual(AVAILABLE, result);
        }

        [Test]
        public void Evaluate_InProgressBeatsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = MakeFreshState();

            int result = Evaluate(registry, case01, state, currentCaseId: "case01");
            Assert.AreEqual(IN_PROGRESS, result);
        }

        [Test]
        public void Evaluate_CompletedBeatsInProgress()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = MakeFreshState();
            MarkCompleted(state, "case01", "loyal_to_chaos");

            int result = Evaluate(registry, case01, state, currentCaseId: "case01");
            Assert.AreEqual(COMPLETED, result, "Once completed, replay is Completed (not InProgress) even if currentCaseId still matches.");
        }

        [Test]
        public void Evaluate_NullCase_ReturnsLocked()
        {
            var (registry, _, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = MakeFreshState();
            int result = Evaluate(registry, null, state, currentCaseId: "");
            Assert.AreEqual(LOCKED, result);
        }

        [Test]
        public void Evaluate_NullState_ReturnsLocked()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            int result = Evaluate(registry, case01, null, currentCaseId: "");
            Assert.AreEqual(LOCKED, result);
        }

        [Test]
        public void DescribeMissingPrerequisites_ListsPrereqTitles_ByOrder()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            SetTitle(case01, "Votos de Cristal");
            SetPrerequisites(case02, new[] { case01 });
            var state = MakeFreshState();

            string missing = DescribeMissing(registry, case02, state);
            Assert.AreEqual("Votos de Cristal", missing);
        }

        [Test]
        public void DescribeMissingPrerequisites_Empty_WhenAllCompleted()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            SetPrerequisites(case02, new[] { case01 });
            var state = MakeFreshState();
            MarkCompleted(state, "case01", "metal_heart");

            string missing = DescribeMissing(registry, case02, state);
            Assert.AreEqual("", missing);
        }

        // ── Reflection helpers ───────────────────────────────────────────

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

        private static (object registry, UnityEngine.ScriptableObject c01, UnityEngine.ScriptableObject c02)
            MakeTwoCaseRegistry(bool alwaysAvailable01)
        {
            var registry = UnityEngine.ScriptableObject.CreateInstance(RegistryType());
            var case01 = MakeCaseData("case01", "Case 01");
            var case02 = MakeCaseData("case02", "Case 02");

            var entryType = RegistryType().Assembly.GetType("G3MM4.Gameplay.Lobby.Data.LobbyCaseEntry");
            var entriesArr = Array.CreateInstance(entryType, 2);
            entriesArr.SetValue(MakeEntry(entryType, case01, alwaysAvailable01), 0);
            entriesArr.SetValue(MakeEntry(entryType, case02, alwaysAvailable: false), 1);

            var casesField = RegistryType().GetField("_cases", BindingFlags.NonPublic | BindingFlags.Instance);
            casesField.SetValue(registry, entriesArr);
            return (registry, case01, case02);
        }

        private static object MakeEntry(Type entryType, object caseData, bool alwaysAvailable)
        {
            object entry = Activator.CreateInstance(entryType);
            entryType.GetField("CaseData").SetValue(entry, caseData);
            entryType.GetField("AlwaysAvailable").SetValue(entry, alwaysAvailable);
            return entry;
        }

        private static UnityEngine.ScriptableObject MakeCaseData(string caseId, string title)
        {
            var so = UnityEngine.ScriptableObject.CreateInstance(CaseDataType());
            CaseDataType().GetField("_caseId", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(so, caseId);
            CaseDataType().GetField("_title", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(so, title);
            return so;
        }

        private static void SetTitle(object caseData, string title) =>
            CaseDataType().GetField("_title", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(caseData, title);

        private static void SetPrerequisites(object caseData, object[] prereqs)
        {
            var arr = Array.CreateInstance(CaseDataType(), prereqs.Length);
            for (int i = 0; i < prereqs.Length; i++) arr.SetValue(prereqs[i], i);
            CaseDataType().GetField("_prerequisites", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(caseData, arr);
        }

        private static void SetRegistryEntryAlwaysAvailable(object registry, int index, bool value)
        {
            var casesField = RegistryType().GetField("_cases", BindingFlags.NonPublic | BindingFlags.Instance);
            var arr = (Array)casesField.GetValue(registry);
            var entry = arr.GetValue(index);
            var entryType = entry.GetType();
            entryType.GetField("AlwaysAvailable").SetValue(entry, value);
            arr.SetValue(entry, index);
        }

        private static int Evaluate(object registry, object caseData, object state, string currentCaseId)
        {
            var mi = RegistryType().GetMethod("Evaluate", BindingFlags.Public | BindingFlags.Instance);
            object result = mi.Invoke(registry, new object[] { caseData, state, currentCaseId });
            return (int)result;
        }

        private static string DescribeMissing(object registry, object caseData, object state)
        {
            var mi = RegistryType().GetMethod("DescribeMissingPrerequisites",
                BindingFlags.Public | BindingFlags.Instance);
            return (string)mi.Invoke(registry, new object[] { caseData, state });
        }
    }
}
