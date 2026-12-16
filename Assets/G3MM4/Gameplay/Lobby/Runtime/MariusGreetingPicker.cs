namespace G3MM4.Gameplay.Lobby.Runtime
{
    public enum MariusSituation { FirstVisit = 0, CaseInProgress = 1, AfterCase = 2, AllCasesDone = 3 }

    /// <summary>Pure rule for which kind of line Marius greets with, kept apart so it can be tested.</summary>
    public static class MariusGreetingPicker
    {
        public static MariusSituation Pick(int completedCases, int totalCases, bool hasOpenCase)
        {
            if (totalCases > 0 && completedCases >= totalCases) return MariusSituation.AllCasesDone;
            if (hasOpenCase) return MariusSituation.CaseInProgress;
            return completedCases > 0 ? MariusSituation.AfterCase : MariusSituation.FirstVisit;
        }
    }
}
