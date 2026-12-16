using System.Text;
using G3MM4.Cases;

namespace G3MM4.Lobby
{
    /// <summary>Availability and prerequisite logic of the Lobby case registry.</summary>
    public static class LobbyCaseRules
    {
        /// <summary>Entry whose case id matches, or <c>default</c> (null case) when none does.</summary>
        public static LobbyCaseEntry Find(this ILobbyCaseRegistry registry, string caseId)
        {
            var cases = registry?.Cases;
            if (cases == null || string.IsNullOrEmpty(caseId)) return default;
            for (int i = 0; i < cases.Count; i++)
                if (cases[i].CaseData != null && cases[i].CaseData.CaseId == caseId)
                    return cases[i];
            return default;
        }

        /// <summary>
        /// Quick "can I select and start this case?" check: Available or
        /// InProgress both count as yes. Keeps the old boolean contract for
        /// legacy callers; new UI branches on <see cref="Evaluate"/>.
        /// </summary>
        public static bool IsAvailable(this ILobbyCaseRegistry registry, string caseId, LobbyState state)
        {
            var entry = registry.Find(caseId);
            if (entry.CaseData == null || state == null) return false;
            if (entry.AlwaysAvailable) return true;
            return AllPrerequisitesCompleted(entry.CaseData, state);
        }

        /// <summary>
        /// Full availability of a case: completion beats everything, then the
        /// AlwaysAvailable override or prerequisites unlock it, then the
        /// current case id marks it in progress.
        /// </summary>
        public static CaseAvailability Evaluate(this ILobbyCaseRegistry registry, ICaseData caseData,
            LobbyState state, string currentCaseId)
        {
            if (caseData == null || state == null) return CaseAvailability.Locked;
            if (state.HasCompleted(caseData.CaseId)) return CaseAvailability.Completed;

            var entry = registry.Find(caseData.CaseId);
            bool unlocked = entry.AlwaysAvailable || AllPrerequisitesCompleted(caseData, state);
            if (!unlocked) return CaseAvailability.Locked;

            if (!string.IsNullOrEmpty(currentCaseId) && currentCaseId == caseData.CaseId)
                return CaseAvailability.InProgress;

            return CaseAvailability.Available;
        }

        /// <summary>
        /// Titles (or ids, when a title is empty) of the prerequisites still
        /// missing, comma separated; empty when all are done. Null entries are
        /// skipped here because they have no name to show.
        /// </summary>
        public static string DescribeMissingPrerequisites(this ILobbyCaseRegistry registry, ICaseData caseData,
            LobbyState state)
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

        private static bool AllPrerequisitesCompleted(ICaseData caseData, LobbyState state)
        {
            var prereqs = caseData.Prerequisites;
            if (prereqs == null || prereqs.Count == 0) return true;
            for (int i = 0; i < prereqs.Count; i++)
            {
                var prereq = prereqs[i];
                // A null entry is a broken reference: it fails the gate instead
                // of counting as done, so a missing case file can't unlock the
                // next one.
                if (prereq == null) return false;
                if (!state.HasCompleted(prereq.CaseId)) return false;
            }
            return true;
        }
    }
}
