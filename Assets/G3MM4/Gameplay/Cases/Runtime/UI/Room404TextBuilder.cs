using System.Text;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Pure text renderers for the Room 404 scene UI. Isolated from
    /// <see cref="Room404SceneController"/> so the presentation strings
    /// can be tested/tweaked without dragging in Unity component wiring.
    /// </summary>
    public static class Room404TextBuilder
    {
        public static string BuildObjective(CaseController caseController, bool eidolonConversationComplete)
        {
            if (caseController == null || !caseController.State.IsStarted)
                return "Objective: recover the active case context.";

            CaseObjective objective = caseController.State.CurrentObjective;
            if (objective.Type == CaseObjectiveType.MakeDecision && !eidolonConversationComplete)
                return "Objective: talk to Eidolon-404 before deciding Vesper's fate.";

            if (string.IsNullOrWhiteSpace(objective.Title))
                return "Objective: inspect Room 404.";

            return $"Objective: {objective.Title}\n{objective.Description}";
        }

        public static string BuildTruth(CaseData caseData, bool eidolonConversationComplete)
        {
            if (!eidolonConversationComplete)
                return "A private companion link is still active. Hear Eidolon-404 before choosing what to do with Vesper's secret.";

            return caseData != null && !string.IsNullOrWhiteSpace(caseData.Truth)
                ? "Vesper was not meeting an Inquisitor. The second presence is Eidolon-404, an illegal companion AI."
                : "No active case truth is available.";
        }

        public static string BuildContext(
            CaseController caseController, CaseData caseData, bool eidolonConversationComplete)
        {
            if (caseController == null || !caseController.State.IsStarted || caseData == null)
                return "No persistent case context was found. Enter Room 404 from the Aegis-7 scene to preserve investigation state.";

            var sb = new StringBuilder();
            sb.AppendLine(caseData.Title);
            sb.AppendLine("Silas suspects Vesper. The room evidence points to a private companion link.");
            sb.AppendLine();

            AppendDiscoveredShards(sb, caseController);
            AppendCompletedObjectives(sb, caseController);

            sb.AppendLine(eidolonConversationComplete
                ? "Eidolon testimony recorded. Final decision unlocked."
                : "Final decision locked until Eidolon-404 has spoken.");

            return sb.ToString();
        }

        private static void AppendDiscoveredShards(StringBuilder sb, CaseController caseController)
        {
            sb.Append("Discovered shards: ");
            bool hasShards = false;
            bool first = true;
            if (caseController.Inventory != null)
            {
                foreach (RuneShard shard in caseController.Inventory.DiscoveredShards)
                {
                    if (shard == null) continue;
                    hasShards = true;
                    if (!first) sb.Append(", ");
                    sb.Append(shard.AncestralWord);
                    first = false;
                }
            }
            if (!hasShards) sb.Append("none");
            sb.AppendLine();
        }

        private static void AppendCompletedObjectives(StringBuilder sb, CaseController caseController)
        {
            sb.Append("Completed objectives: ");
            bool hasObjectives = false;
            bool first = true;
            foreach (string objectiveId in caseController.State.CompletedObjectiveIds)
            {
                if (string.IsNullOrWhiteSpace(objectiveId)) continue;
                hasObjectives = true;
                if (!first) sb.Append(", ");
                sb.Append(objectiveId);
                first = false;
            }
            if (!hasObjectives) sb.Append("none");
            sb.AppendLine();
        }
    }
}
