using G3MM4.Lobby;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>LobbyCaseRules.Evaluate</c> and
    /// <c>DescribeMissingPrerequisites</c>, on fake cases. Ported from Unity.
    /// </summary>
    public class LobbyCaseRegistryTests
    {
        [Test]
        public void Evaluate_NoPrerequisites_IsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = new LobbyState();

            Assert.AreEqual(CaseAvailability.Available, registry.Evaluate(case01, state, currentCaseId: ""));
        }

        [Test]
        public void Evaluate_AlwaysAvailableOverride_UnlocksEvenWithoutPrereqs()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: true);
            case02.Prerequisites = new[] { case01 };
            registry.Entries[1] = new LobbyCaseEntry(case02, alwaysAvailable: true);
            var state = new LobbyState();

            Assert.AreEqual(CaseAvailability.Available, registry.Evaluate(case02, state, currentCaseId: ""),
                "AlwaysAvailable=true should override prerequisite gating.");
        }

        [Test]
        public void Evaluate_MissingPrerequisite_IsLocked()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            case02.Prerequisites = new[] { case01 };
            var state = new LobbyState();

            Assert.AreEqual(CaseAvailability.Locked, registry.Evaluate(case02, state, currentCaseId: ""));
        }

        [Test]
        public void Evaluate_PrerequisiteCompleted_UnlocksCase()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            case02.Prerequisites = new[] { case01 };
            var state = new LobbyState();
            state.MarkCompleted("case01", "metal_heart");

            Assert.AreEqual(CaseAvailability.Available, registry.Evaluate(case02, state, currentCaseId: ""));
        }

        [Test]
        public void Evaluate_InProgressBeatsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = new LobbyState();

            Assert.AreEqual(CaseAvailability.InProgress, registry.Evaluate(case01, state, currentCaseId: "case01"));
        }

        [Test]
        public void Evaluate_CompletedBeatsInProgress()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            var state = new LobbyState();
            state.MarkCompleted("case01", "loyal_to_chaos");

            Assert.AreEqual(CaseAvailability.Completed, registry.Evaluate(case01, state, currentCaseId: "case01"),
                "Once completed, replay is Completed (not InProgress) even if currentCaseId still matches.");
        }

        [Test]
        public void Evaluate_NullCase_ReturnsLocked()
        {
            var (registry, _, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            Assert.AreEqual(CaseAvailability.Locked, registry.Evaluate(null, new LobbyState(), currentCaseId: ""));
        }

        [Test]
        public void Evaluate_NullState_ReturnsLocked()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            Assert.AreEqual(CaseAvailability.Locked, registry.Evaluate(case01, null, currentCaseId: ""));
        }

        [Test]
        public void DescribeMissingPrerequisites_ListsPrereqTitles_ByOrder()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            case01.Title = "Votos de Cristal";
            case02.Prerequisites = new[] { case01 };

            Assert.AreEqual("Votos de Cristal", registry.DescribeMissingPrerequisites(case02, new LobbyState()));
        }

        [Test]
        public void DescribeMissingPrerequisites_Empty_WhenAllCompleted()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry(alwaysAvailable01: false);
            case02.Prerequisites = new[] { case01 };
            var state = new LobbyState();
            state.MarkCompleted("case01", "metal_heart");

            Assert.AreEqual("", registry.DescribeMissingPrerequisites(case02, state));
        }

        private static (FakeLobbyCaseRegistry, FakeCaseData, FakeCaseData) MakeTwoCaseRegistry(bool alwaysAvailable01)
        {
            var case01 = new FakeCaseData { CaseId = "case01", Title = "Case 01" };
            var case02 = new FakeCaseData { CaseId = "case02", Title = "Case 02" };
            var registry = new FakeLobbyCaseRegistry();
            registry.Entries.Add(new LobbyCaseEntry(case01, alwaysAvailable01));
            registry.Entries.Add(new LobbyCaseEntry(case02, alwaysAvailable: false));
            return (registry, case01, case02);
        }
    }
}
