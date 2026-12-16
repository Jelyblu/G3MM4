using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Detective.Data;

namespace G3MM4.Gameplay.Detective.Runtime
{
    /// <summary>
    /// Reads the live case (title, briefing, current objective and decoded
    /// shards) into a <see cref="DetectivePromptContext"/>. Kept apart from
    /// the UI so the communicator stays a thin view.
    /// </summary>
    public static class DetectiveContextCollector
    {
        public static DetectivePromptContext Collect(
            CaseController controller,
            DetectiveCommunicatorConfig config,
            DetectiveQuestionKind kind,
            string question,
            int hintsLeft)
        {
            string persona = config != null ? config.Persona : DetectiveCommunicatorConfig.DefaultPersona;
            var caseData = controller != null ? controller.CaseData : null;
            var state = controller != null ? controller.State : null;
            bool running = state != null && state.IsStarted && !state.IsCompleted;

            return new DetectivePromptContext(
                persona,
                caseData != null ? caseData.Title : string.Empty,
                caseData != null ? caseData.Briefing : string.Empty,
                running ? state.CurrentObjective.Title : string.Empty,
                running ? state.CurrentObjective.Description : string.Empty,
                KnownWords(controller),
                kind,
                question,
                hintsLeft);
        }

        private static IReadOnlyList<DetectiveWord> KnownWords(CaseController controller)
        {
            var words = new List<DetectiveWord>();
            var inventory = controller != null ? controller.Inventory : null;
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
