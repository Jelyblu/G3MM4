using G3MM4.Cases;
using G3MM4.Lobby;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// A null entry inside a case's prerequisites is an unsatisfied gate
    /// (Locked), never "auto-completed", so a broken reference can't unlock
    /// a case early. Ported from Unity.
    /// </summary>
    public class LobbyCaseRegistryNullPrereqTests
    {
        [Test]
        public void Evaluate_NullPrerequisite_IsLocked()
        {
            var (registry, _, case02) = MakeTwoCaseRegistry();
            case02.Prerequisites = new ICaseData[] { null };

            Assert.AreEqual(CaseAvailability.Locked, registry.Evaluate(case02, new LobbyState(), ""),
                "A null prerequisite must NOT be treated as satisfied.");
        }

        [Test]
        public void Evaluate_MixedRealAndNullPrerequisite_IsLocked()
        {
            var (registry, case01, case02) = MakeTwoCaseRegistry();
            case02.Prerequisites = new ICaseData[] { case01, null };
            var state = new LobbyState();
            state.MarkCompleted("case01", "metal_heart");

            Assert.AreEqual(CaseAvailability.Locked, registry.Evaluate(case02, state, ""),
                "Any null in prereqs must fail the gate, even when the real refs are satisfied.");
        }

        [Test]
        public void Evaluate_EmptyPrerequisites_IsAvailable()
        {
            var (registry, case01, _) = MakeTwoCaseRegistry();
            Assert.AreEqual(CaseAvailability.Available, registry.Evaluate(case01, new LobbyState(), ""),
                "Empty prereq array remains 'available' — only NULL entries are dangerous.");
        }

        private static (FakeLobbyCaseRegistry, FakeCaseData, FakeCaseData) MakeTwoCaseRegistry()
        {
            var case01 = new FakeCaseData { CaseId = "case01" };
            var case02 = new FakeCaseData { CaseId = "case02" };
            var registry = new FakeLobbyCaseRegistry();
            registry.Entries.Add(new LobbyCaseEntry(case01, false));
            registry.Entries.Add(new LobbyCaseEntry(case02, false));
            return (registry, case01, case02);
        }
    }
}
