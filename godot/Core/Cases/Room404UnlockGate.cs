using System;
using G3MM4.Interrogation;

namespace G3MM4.Cases
{
    /// <summary>
    /// Answers "can the player enter Room 404 yet?" for the entrance button.
    /// Combines: whether the required NPC (Aegis-7 by default) has been
    /// interrogated / the objective completed / the case advanced past the
    /// interrogation step, and whether the interrogation UI has been closed
    /// after a successful outcome. Owned by the Room 404 entrance button.
    /// </summary>
    public sealed class Room404UnlockGate
    {
        private readonly string _requiredNpcId;
        private readonly string _completedObjectiveId;

        public Room404UnlockGate(string requiredNpcId, string completedObjectiveId = "interrogate_aegis")
        {
            _requiredNpcId = requiredNpcId ?? "";
            _completedObjectiveId = completedObjectiveId ?? "";
        }

        /// <summary>
        /// True when either the current-session flag was raised (via a
        /// success event) or the case state itself says the room is unlocked.
        /// Unity took the CaseController; its <c>State</c> is all this reads.
        /// </summary>
        public bool IsUnlocked(CaseRuntimeState caseState, bool interrogationSucceededThisSession)
        {
            if (interrogationSucceededThisSession) return true;
            return CaseHasRoomUnlocked(caseState);
        }

        public bool MatchesRequiredNpc(INpcProfile npc)
        {
            if (string.IsNullOrWhiteSpace(_requiredNpcId)) return true;
            return npc != null && string.Equals(npc.NpcId, _requiredNpcId, StringComparison.OrdinalIgnoreCase);
        }

        private bool CaseHasRoomUnlocked(CaseRuntimeState state)
        {
            if (state == null || !state.IsStarted) return false;
            if (HasInterrogatedRequiredNpc(state)) return true;

            CaseObjective objective = state.CurrentObjective;
            return objective.Type == CaseObjectiveType.MakeDecision
                || objective.Type == CaseObjectiveType.Report
                || state.IsCompleted
                || HasCompletedObjective(state, _completedObjectiveId);
        }

        private bool HasInterrogatedRequiredNpc(CaseRuntimeState state)
        {
            if (string.IsNullOrWhiteSpace(_requiredNpcId)) return false;
            foreach (string npcId in state.InterrogatedNpcIds)
                if (string.Equals(npcId, _requiredNpcId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static bool HasCompletedObjective(CaseRuntimeState state, string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId)) return false;
            foreach (string completed in state.CompletedObjectiveIds)
                if (string.Equals(completed, objectiveId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
