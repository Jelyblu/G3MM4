using G3MM4.Reconstruction;

namespace G3MM4.Cases
{
    /// <summary>
    /// The decisions of <c>CaseReconstructionBinder</c>, engine-free so they can be tested:
    /// when the simulation panel opens, when its reopen button shows and which success
    /// completes the objective.
    /// </summary>
    public static class CaseReconstructionRules
    {
        /// <summary>True while the case runs and its current objective is ReconstructScene.</summary>
        public static bool IsReconstructionCurrent(CaseRuntimeState state) =>
            state != null && state.IsStarted && !state.IsCompleted &&
            state.CurrentObjective.Type == CaseObjectiveType.ReconstructScene;

        /// <summary>Whether a newly current objective should open the panel by itself.</summary>
        public static bool ShouldOpenOnObjective(bool openOnObjective, CaseObjective objective) =>
            openOnObjective && objective.Type == CaseObjectiveType.ReconstructScene;

        /// <summary>The reopen button shows only while the objective is current and the panel is closed.</summary>
        public static bool ShouldShowReopen(CaseRuntimeState state, bool hasPanel, bool panelOpen) =>
            IsReconstructionCurrent(state) && hasPanel && !panelOpen;

        /// <summary>Only the current objective's own puzzle completes it.</summary>
        public static bool ShouldCompleteOnSuccess(bool advanceOnSuccess, CaseRuntimeState state, IReconstructionPuzzle solved)
        {
            if (!advanceOnSuccess || state == null) return false;
            if (!state.IsStarted || state.IsCompleted) return false;

            CaseObjective objective = state.CurrentObjective;
            return objective.Type == CaseObjectiveType.ReconstructScene && objective.ReconstructionPuzzle == solved;
        }
    }
}
