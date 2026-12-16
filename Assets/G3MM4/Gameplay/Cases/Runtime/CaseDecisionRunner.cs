using G3MM4.Gameplay.Cases.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    /// <summary>
    /// Static helper: given a <see cref="CaseController"/> and an ending
    /// index, walks the case state to the MakeDecision objective if it
    /// hasn't been reached yet, selects the ending, and closes any
    /// trailing Report objective — so a single click reliably finishes
    /// the case regardless of where the objective pointer currently is.
    ///
    /// Used by dev-scene decision buttons and by Case02Test's decision
    /// panel. Case01's Room404DecisionFlow does the same work inline;
    /// this is the extracted, generic version other cases can reuse.
    /// </summary>
    public static class CaseDecisionRunner
    {
        public static bool PickEnding(CaseController controller, int endingIndex)
        {
            if (controller == null) return false;
            if (controller.CaseData?.Endings == null || endingIndex < 0
                || endingIndex >= controller.CaseData.Endings.Length)
            {
                Debug.LogWarning($"[CaseDecisionRunner] Invalid endingIndex {endingIndex}.");
                return false;
            }
            if (!controller.State.IsStarted)
            {
                Debug.LogWarning("[CaseDecisionRunner] Case has not started — cannot pick ending.");
                return false;
            }

            AdvanceUntilDecisionOrCompleted(controller);
            if (controller.State.IsCompleted) return false;

            bool selected = controller.SelectEnding(endingIndex);
            if (!selected) return false;

            AdvanceIfCurrentIs(controller, CaseObjectiveType.MakeDecision);
            AdvanceIfCurrentIs(controller, CaseObjectiveType.Report);
            return true;
        }

        private static void AdvanceUntilDecisionOrCompleted(CaseController controller)
        {
            // Bounded loop — never more objectives than the CaseData declares.
            int max = controller.CaseData?.Objectives?.Length ?? 0;
            for (int i = 0; i < max; i++)
            {
                if (controller.State.IsCompleted) return;
                if (controller.State.CurrentObjective.Type == CaseObjectiveType.MakeDecision) return;
                controller.CompleteCurrentObjective();
            }
        }

        private static void AdvanceIfCurrentIs(CaseController controller, CaseObjectiveType type)
        {
            if (controller.State.IsCompleted) return;
            if (controller.State.CurrentObjective.Type != type) return;
            controller.CompleteCurrentObjective();
        }
    }
}
