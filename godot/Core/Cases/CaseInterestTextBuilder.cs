using System.Collections.Generic;
using G3MM4.Prompts;
using G3MM4.Shards;

namespace G3MM4.Cases
{
    /// <summary>
    /// Renders the human-readable "inspection" text and the Marius detective
    /// prompt for a case interest object. Pure strings, so it can be unit-tested
    /// and swapped for a localized version.
    /// </summary>
    public static class CaseInterestTextBuilder
    {
        public static string BuildInspection(
            bool isUseful,
            string caseInformation,
            string irrelevantInformation,
            IRuneShard rewardShard)
        {
            if (isUseful)
            {
                if (!string.IsNullOrWhiteSpace(caseInformation)) return caseInformation;
                if (rewardShard == null) return "Object marked as relevant, but no shard is configured.";

                return
                    $"Shard: {rewardShard.DisplayName}\n" +
                    $"World term: {rewardShard.AncestralWord}\n" +
                    $"Internal meaning: {rewardShard.BajoDialecto}\n" +
                    $"Category: {rewardShard.Category}\n" +
                    $"Note: {rewardShard.Description}";
            }

            if (!string.IsNullOrWhiteSpace(irrelevantInformation)) return irrelevantInformation;
            return "There is no clear connection to the case. It may be environmental noise or scene dressing.";
        }

        public static string BuildDetectivePrompt(
            string displayName,
            bool isUseful,
            IRuneShard rewardShard,
            bool shardWasNew,
            string inspectionInfo,
            IPromptAsset optionalPromptOverride = null)
        {
            var subs = BuildDetectiveSubstitutions(displayName, isUseful, rewardShard, shardWasNew, inspectionInfo);

            // Same as Unity's PromptTemplateRenderer.Render(PromptAsset, …): few-shots + template.
            if (optionalPromptOverride != null && !string.IsNullOrWhiteSpace(optionalPromptOverride.Template))
                return PromptTemplateRenderer.Render(optionalPromptOverride.BuildRaw(), subs);

            return PromptTemplateRenderer.Render(DefaultDetectiveTemplate, subs);
        }

        /// <summary>
        /// Default hardcoded template, exposed so a prompt asset can be seeded from it.
        /// </summary>
        public const string DefaultDetectiveTemplate =
            "[CaseInterestInspection]\n" +
            "Act as Marius, G3MM4's detective mentor. Respond in English, with a cyberpunk noir voice, maximum 2 sentences. " +
            "Stay in character and do not mention that you are a model.\n\n" +
            "Inspected object: {DisplayName}\n" +
            "Classification: {Classification}\n" +
            "{ShardLine}\n" +
            "New shard in inventory: {NewShard}\n" +
            "Scan information: {ScanInformation}";

        private static IReadOnlyDictionary<string, string> BuildDetectiveSubstitutions(
            string displayName, bool isUseful, IRuneShard rewardShard, bool shardWasNew, string inspectionInfo)
        {
            string relevance = isUseful ? "relevant to the case" : "trash or false lead";
            string shardLine = rewardShard == null
                ? "It does not grant a language shard."
                : $"It grants shard {rewardShard.DisplayName}: {rewardShard.AncestralWord} maps to {rewardShard.BajoDialecto}.";

            return new Dictionary<string, string>
            {
                { "DisplayName",    displayName ?? "" },
                { "Classification", relevance },
                { "ShardLine",      shardLine },
                { "NewShard",       shardWasNew ? "yes" : "no" },
                { "ScanInformation", inspectionInfo ?? "" }
            };
        }
    }
}
