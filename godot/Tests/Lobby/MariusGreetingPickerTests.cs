using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class MariusGreetingPickerTests
    {
        private const int FirstVisit = 0, CaseInProgress = 1, AfterCase = 2, AllCasesDone = 3;

        [Test]
        public void FreshSave_IsFirstVisit() => Assert.AreEqual(FirstVisit, Pick(0, 2, false));

        [Test]
        public void OpenCase_WinsOverClosedOnes() => Assert.AreEqual(CaseInProgress, Pick(1, 3, true));

        [Test]
        public void ClosedCaseAndMoreWaiting_IsAfterCase() => Assert.AreEqual(AfterCase, Pick(1, 2, false));

        [Test]
        public void EveryCaseClosed_IsAllDone_EvenWithAStaleOpenFlag() => Assert.AreEqual(AllCasesDone, Pick(2, 2, true));

        [Test]
        public void EmptyRegistry_NeverClaimsAllDone() => Assert.AreEqual(FirstVisit, Pick(0, 0, false));

        private static int Pick(int completed, int total, bool open) =>
            (int)MariusGreetingPicker.Pick(completed, total, open);
    }

    /// <summary>The save-reading half of MariusGreeting.PickLine, moved to Core with the Godot port.</summary>
    public class MariusGreetingPickerStateTests
    {
        [Test]
        public void LastActiveCaseNotCompleted_IsInProgress()
        {
            var state = new LobbyState { lastActiveCaseId = "case_01" };
            Assert.AreEqual(MariusSituation.CaseInProgress, MariusGreetingPicker.Pick(state, 2));
        }

        [Test]
        public void LastActiveCaseCompleted_IsAfterCase()
        {
            var state = new LobbyState { lastActiveCaseId = "case_01" };
            state.MarkCompleted("case_01", "e1");
            Assert.AreEqual(MariusSituation.AfterCase, MariusGreetingPicker.Pick(state, 2));
        }

        [Test]
        public void NullState_IsFirstVisit() =>
            Assert.AreEqual(MariusSituation.FirstVisit, MariusGreetingPicker.Pick(null, 2));

        [Test]
        public void PoolFor_PicksTheSituationsLines()
        {
            var lines = new Lines();
            Assert.AreSame(lines.AfterCase, MariusGreetingPicker.PoolFor(lines, MariusSituation.AfterCase));
            Assert.AreSame(lines.AllCasesDone, MariusGreetingPicker.PoolFor(lines, MariusSituation.AllCasesDone));
            Assert.AreSame(lines.CaseInProgress, MariusGreetingPicker.PoolFor(lines, MariusSituation.CaseInProgress));
            Assert.AreSame(lines.FirstVisit, MariusGreetingPicker.PoolFor(lines, MariusSituation.FirstVisit));
            Assert.IsNull(MariusGreetingPicker.PoolFor(null, MariusSituation.FirstVisit));
        }

        private sealed class Lines : IMariusLineSet
        {
            public System.Collections.Generic.IReadOnlyList<string> FirstVisit { get; } = new[] { "a" };
            public System.Collections.Generic.IReadOnlyList<string> CaseInProgress { get; } = new[] { "b" };
            public System.Collections.Generic.IReadOnlyList<string> AfterCase { get; } = new[] { "c" };
            public System.Collections.Generic.IReadOnlyList<string> AllCasesDone { get; } = new[] { "d" };
        }
    }
}
