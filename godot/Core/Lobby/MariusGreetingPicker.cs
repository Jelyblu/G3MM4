namespace G3MM4.Lobby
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

        /// <summary>The situation for a save: a case is open while it was entered last and is not closed yet.</summary>
        public static MariusSituation Pick(LobbyState state, int totalCases)
        {
            int completed = state != null ? state.completedCaseIds.Count : 0;
            bool open = state != null && !string.IsNullOrEmpty(state.lastActiveCaseId)
                        && !state.completedCaseIds.Contains(state.lastActiveCaseId);
            return Pick(completed, totalCases, open);
        }

        /// <summary>The lines Marius picks from in a situation; null when the set is missing.</summary>
        public static System.Collections.Generic.IReadOnlyList<string> PoolFor(IMariusLineSet lines, MariusSituation situation)
        {
            if (lines == null) return null;
            switch (situation)
            {
                case MariusSituation.AllCasesDone: return lines.AllCasesDone;
                case MariusSituation.CaseInProgress: return lines.CaseInProgress;
                case MariusSituation.AfterCase: return lines.AfterCase;
                default: return lines.FirstVisit;
            }
        }
    }
}
