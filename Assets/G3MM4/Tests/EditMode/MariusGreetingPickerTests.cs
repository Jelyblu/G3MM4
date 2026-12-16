using NUnit.Framework;

namespace G3MM4.Tests
{
    public class MariusGreetingPickerTests
    {
        private const string Type = "G3MM4.Gameplay.Lobby.Runtime.MariusGreetingPicker";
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
            (int)TestTypeLookup.Find(Type).GetMethod("Pick").Invoke(null, new object[] { completed, total, open });
    }
}
