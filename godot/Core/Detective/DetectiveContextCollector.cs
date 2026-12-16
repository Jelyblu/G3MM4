using System.Collections.Generic;
using G3MM4.Cases;

namespace G3MM4.Detective
{
    /// <summary>
    /// Reads the live case (title, briefing, current objective and decoded
    /// shards) into a <see cref="DetectivePromptContext"/>. Kept apart from
    /// the UI so the communicator stays a thin view. Unity took the
    /// CaseController; here its CaseData, State and Inventory are passed.
    /// </summary>
    public static class DetectiveContextCollector
    {
        public static DetectivePromptContext Collect(
            ICaseData caseData,
            CaseRuntimeState state,
            RuneShardInventory inventory,
            IDetectiveCommunicatorConfig config,
            DetectiveQuestionKind kind,
            string question,
            int hintsLeft)
        {
            string persona = config != null ? config.Persona : DetectiveCommunicatorDefaults.Persona;
            bool running = state != null && state.IsStarted && !state.IsCompleted;

            return new DetectivePromptContext(
                persona,
                caseData != null ? caseData.Title : string.Empty,
                caseData != null ? caseData.Briefing : string.Empty,
                running ? state.CurrentObjective.Title : string.Empty,
                running ? state.CurrentObjective.Description : string.Empty,
                KnownWords(inventory),
                kind,
                question,
                hintsLeft);
        }

        private static IReadOnlyList<DetectiveWord> KnownWords(RuneShardInventory inventory)
        {
            var words = new List<DetectiveWord>();
            if (inventory == null) return words;

            foreach (var shard in inventory.DiscoveredShards)
            {
                if (shard == null || string.IsNullOrWhiteSpace(shard.AncestralWord)) continue;
                words.Add(new DetectiveWord(shard.AncestralWord, shard.BajoDialecto));
            }
            return words;
        }
    }
}
