using System;
using System.Collections.Generic;
using System.Text;
using G3MM4.Gameplay.Cases.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Lobby.Data
{
    /// <summary>
    /// One entry in the <see cref="LobbyCaseRegistry"/> — pairs a
    /// <see cref="CaseData"/> asset with an unlock override.
    /// </summary>
    [Serializable]
    public struct LobbyCaseEntry
    {
        [Tooltip("The CaseData asset for this chapter.")]
        public CaseData CaseData;

        [Tooltip("If true, this case is always selectable regardless of prerequisites declared on the CaseData asset.")]
        public bool AlwaysAvailable;
    }

    /// <summary>
    /// Editable registry of the chapters/cases the player can enter from
    /// the Lobby. Order in the array only controls display order; unlock
    /// rules are declared per-case on <see cref="CaseData.Prerequisites"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "LobbyCaseRegistry", menuName = "G3MM4/Data/Lobby Case Registry")]
    public class LobbyCaseRegistry : ScriptableObject
    {
        [SerializeField] private LobbyCaseEntry[] _cases;

        public IReadOnlyList<LobbyCaseEntry> Cases => _cases ?? Array.Empty<LobbyCaseEntry>();

        public LobbyCaseEntry Find(string caseId)
        {
            if (_cases == null || string.IsNullOrEmpty(caseId)) return default;
            for (int i = 0; i < _cases.Length; i++)
                if (_cases[i].CaseData != null && _cases[i].CaseData.CaseId == caseId)
                    return _cases[i];
            return default;
        }

        /// <summary>
        /// Quick "can I select and start this case?" check — Available or
        /// InProgress both count as yes. Locked and Completed cases are
        /// re-enterable via <see cref="Evaluate"/>-branching UI, but this
        /// helper preserves the old boolean contract for legacy callers.
        /// </summary>
        public bool IsAvailable(string caseId, LobbyState state)
        {
            var entry = Find(caseId);
            if (entry.CaseData == null || state == null) return false;
            if (entry.AlwaysAvailable) return true;
            return AllPrerequisitesCompleted(entry.CaseData, state);
        }

        /// <summary>
        /// Full availability status of a case. Considers completion, active
        /// (in-progress) state, prerequisites, and the AlwaysAvailable
        /// override on the registry entry.
        /// </summary>
        public CaseAvailability Evaluate(CaseData caseData, LobbyState state, string currentCaseId)
        {
            if (caseData == null || state == null) return CaseAvailability.Locked;
            if (state.HasCompleted(caseData.CaseId)) return CaseAvailability.Completed;

            var entry = Find(caseData.CaseId);
            bool unlocked = entry.AlwaysAvailable || AllPrerequisitesCompleted(caseData, state);
            if (!unlocked) return CaseAvailability.Locked;

            if (!string.IsNullOrEmpty(currentCaseId) && currentCaseId == caseData.CaseId)
                return CaseAvailability.InProgress;

            return CaseAvailability.Available;
        }

        /// <summary>
        /// Human-readable list of prerequisite titles that are still missing.
        /// Empty string if all prerequisites are satisfied.
        /// Used to render tooltips like "Requires: Votos de Cristal".
        /// </summary>
        public string DescribeMissingPrerequisites(CaseData caseData, LobbyState state)
        {
            if (caseData?.Prerequisites == null || state == null) return "";
            StringBuilder sb = null;
            foreach (var prereq in caseData.Prerequisites)
            {
                if (prereq == null) continue;
                if (state.HasCompleted(prereq.CaseId)) continue;
                if (sb == null) sb = new StringBuilder();
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(string.IsNullOrEmpty(prereq.Title) ? prereq.CaseId : prereq.Title);
            }
            return sb == null ? "" : sb.ToString();
        }

        private static bool AllPrerequisitesCompleted(CaseData caseData, LobbyState state)
        {
            if (caseData.Prerequisites == null || caseData.Prerequisites.Length == 0) return true;
            for (int i = 0; i < caseData.Prerequisites.Length; i++)
            {
                var prereq = caseData.Prerequisites[i];
                // Null entries in the prerequisites list are treated as an
                // unsatisfied gate — never as "auto-completed". This prevents
                // a broken asset (e.g. Case01 missing on disk) from silently
                // unlocking a case that shouldn't be reachable yet.
                if (prereq == null) return false;
                if (!state.HasCompleted(prereq.CaseId)) return false;
            }
            return true;
        }
    }
}
