using System;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Answers "can the player enter Room 404 yet?" for the entrance button.
    /// Combines: whether the required NPC (Aegis-7 by default) has been
    /// interrogated / the objective completed / the case advanced past the
    /// interrogation step, and whether the interrogation UI has been closed
    /// after a successful outcome. Plain class — owned by
    /// <see cref="Room404EntranceButton"/>.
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
        /// </summary>
        public bool IsUnlocked(CaseController caseController, bool interrogationSucceededThisSession)
        {
            if (interrogationSucceededThisSession) return true;
            return CaseHasRoomUnlocked(caseController);
        }

        public bool MatchesRequiredNpc(NPCProfile npc)
        {
            if (string.IsNullOrWhiteSpace(_requiredNpcId)) return true;
            return npc != null && string.Equals(npc.NpcId, _requiredNpcId, StringComparison.OrdinalIgnoreCase);
        }

        // ── Internals ────────────────────────────────────────────────────

        private bool CaseHasRoomUnlocked(CaseController caseController)
        {
            if (caseController == null || !caseController.State.IsStarted) return false;
            if (HasInterrogatedRequiredNpc(caseController)) return true;

            CaseObjective objective = caseController.State.CurrentObjective;
            return objective.Type == CaseObjectiveType.MakeDecision
                || objective.Type == CaseObjectiveType.Report
                || caseController.State.IsCompleted
                || HasCompletedObjective(caseController, _completedObjectiveId);
        }

        private bool HasInterrogatedRequiredNpc(CaseController caseController)
        {
            if (string.IsNullOrWhiteSpace(_requiredNpcId)) return false;
            foreach (string npcId in caseController.State.InterrogatedNpcIds)
                if (string.Equals(npcId, _requiredNpcId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static bool HasCompletedObjective(CaseController caseController, string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId)) return false;
            foreach (string completed in caseController.State.CompletedObjectiveIds)
                if (string.Equals(completed, objectiveId, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
