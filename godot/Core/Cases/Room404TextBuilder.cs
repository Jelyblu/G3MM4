using System.Text;

namespace G3MM4.Cases
{
    /// <summary>
    /// Pure text renderers for the Room 404 scene UI, kept apart from the
    /// scene controller so the presentation strings can be tested and tweaked.
    /// Unity passed the CaseController; here its <c>State</c> and
    /// <c>Inventory</c> are passed, which is all these read.
    /// </summary>
    public static class Room404TextBuilder
    {
        public static string BuildObjective(CaseRuntimeState caseState, bool eidolonConversationComplete)
        {
            if (caseState == null || !caseState.IsStarted)
                return "Objective: recover the active case context.";

            CaseObjective objective = caseState.CurrentObjective;
            if (objective.Type == CaseObjectiveType.MakeDecision && !eidolonConversationComplete)
                return "Objective: talk to Eidolon-404 before deciding Vesper's fate.";

            if (string.IsNullOrWhiteSpace(objective.Title))
                return "Objective: inspect Room 404.";

            return $"Objective: {objective.Title}\n{objective.Description}";
        }

        public static string BuildTruth(ICaseData caseData, bool eidolonConversationComplete)
        {
            if (!eidolonConversationComplete)
                return "A private companion link is still active. Hear Eidolon-404 before choosing what to do with Vesper's secret.";

            return caseData != null && !string.IsNullOrWhiteSpace(caseData.Truth)
                ? "Vesper was not meeting an Inquisitor. The second presence is Eidolon-404, an illegal companion AI."
                : "No active case truth is available.";
        }

        public static string BuildContext(
            CaseRuntimeState caseState, RuneShardInventory inventory, ICaseData caseData,
            bool eidolonConversationComplete)
        {
            if (caseState == null || !caseState.IsStarted || caseData == null)
                return "No persistent case context was found. Enter Room 404 from the Aegis-7 scene to preserve investigation state.";

            // AppendLine writes "\n" here; Unity's used the OS newline, which is "\n" on Android and Linux.
            var sb = new StringBuilder();
            sb.Append(caseData.Title).Append('\n');
            sb.Append("Silas suspects Vesper. The room evidence points to a private companion link.\n");
            sb.Append('\n');

            AppendDiscoveredShards(sb, inventory);
            AppendCompletedObjectives(sb, caseState);

            sb.Append(eidolonConversationComplete
                ? "Eidolon testimony recorded. Final decision unlocked."
                : "Final decision locked until Eidolon-404 has spoken.").Append('\n');

            return sb.ToString();
        }

        private static void AppendDiscoveredShards(StringBuilder sb, RuneShardInventory inventory)
        {
            sb.Append("Discovered shards: ");
            bool hasShards = false;
            bool first = true;
            if (inventory != null)
            {
                foreach (var shard in inventory.DiscoveredShards)
                {
                    if (shard == null) continue;
                    hasShards = true;
                    if (!first) sb.Append(", ");
                    sb.Append(shard.AncestralWord);
                    first = false;
                }
            }
            if (!hasShards) sb.Append("none");
            sb.Append('\n');
        }

        private static void AppendCompletedObjectives(StringBuilder sb, CaseRuntimeState caseState)
        {
            sb.Append("Completed objectives: ");
            bool hasObjectives = false;
            bool first = true;
            foreach (string objectiveId in caseState.CompletedObjectiveIds)
            {
                if (string.IsNullOrWhiteSpace(objectiveId)) continue;
                hasObjectives = true;
                if (!first) sb.Append(", ");
                sb.Append(objectiveId);
                first = false;
            }
            if (!hasObjectives) sb.Append("none");
            sb.Append('\n');
        }
    }
}
