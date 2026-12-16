using System.Collections.Generic;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Prompts.Runtime;
using G3MM4.Gameplay.Translation.Runtime.UI;

namespace G3MM4.Gameplay.Translation.Runtime
{
    /// <summary>
    /// Pure text builders for the plaintext translation puzzle prompts.
    /// Both templates ("free generation" — model picks the source; "from
    /// source" — model translates text already visible in-game) are exposed
    /// as constants so a designer can seed a <see cref="PromptAsset"/> from
    /// them and iterate the prose without recompiling.
    /// </summary>
    public static class TranslationPromptBuilder
    {
        // ── Difficulty-driven constants ─────────────────────────────────

        public static int WordTargetFor(TranslationGameUI.Difficulty difficulty) => difficulty switch
        {
            TranslationGameUI.Difficulty.Easy   => 5,
            TranslationGameUI.Difficulty.Medium => 8,
            TranslationGameUI.Difficulty.Hard   => 12,
            _ => 8
        };

        public static int DistractorCountFor(TranslationGameUI.Difficulty difficulty) => difficulty switch
        {
            TranslationGameUI.Difficulty.Easy   => 2,
            TranslationGameUI.Difficulty.Medium => 4,
            TranslationGameUI.Difficulty.Hard   => 6,
            _ => 4
        };

        // ── Default templates (source of truth for PromptAsset seeds) ───

        public const string DefaultFreeGenerationTemplate =
            "Create one English-to-Spanish translation puzzle for a cyberpunk language-learning game.\n" +
            "Topic: {Topic}. Difficulty: {Difficulty}. English source length: about {WordTarget} words.\n" +
            "{RetryReminder}" +
            "Output exactly these three lines, with no JSON, no markdown, no commentary:\n" +
            "SOURCE=<one natural English sentence>\n" +
            "TRANSLATION=<Spanish translation only>\n" +
            "DISTRACTORS=<exactly {DistractorCount} plausible Spanish words separated by commas that do not appear in the translation>";

        public const string DefaultFromSourceTemplate =
            "Create one English-to-Spanish translation puzzle from visible UI text.\n" +
            "Topic tag: {Topic}. Difficulty: {Difficulty}.\n" +
            "Keep SOURCE exactly as provided. Translate naturally to Spanish.\n" +
            "Provide exactly {DistractorCount} plausible Spanish distractor words that do not appear in the translation.\n" +
            "{RetryReminder}" +
            "Output exactly these three lines, with no JSON, no markdown, no commentary:\n" +
            "SOURCE={SourceText}\n" +
            "TRANSLATION=<Spanish translation only>\n" +
            "DISTRACTORS=<comma separated Spanish words>";

        // The source goes first and is labelled "Spanish:"; with a SOURCE= output line
        // and a topic tag, gemma4:e2b invented an unrelated military sentence instead.
        public const string DefaultFromSpanishTemplate =
            "Translate this Spanish sentence into simple, natural English.\n" +
            "Spanish: {SourceText}\n" +
            "Then give exactly {DistractorCount} English distractor words (common learner mistakes) that do not appear in your translation.\n" +
            "{RetryReminder}" +
            "Output exactly these two lines, with no JSON, no markdown, no commentary:\n" +
            "TRANSLATION=<the English translation of the Spanish sentence>\n" +
            "DISTRACTORS=<comma separated English words>";

        // ── Public build API ────────────────────────────────────────────

        /// <summary>Spanish source → English answer. Used by the interrogation hack button.</summary>
        public static string BuildFromSpanish(
            string sourceText,
            TranslationGameUI.TopicTag topic,
            TranslationGameUI.Difficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            PromptAsset optionalOverride = null)
        {
            var subs = BuildFromSourceSubstitutions(sourceText, topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFromSpanishTemplate, subs);
        }

        public static string BuildFreeGeneration(
            TranslationGameUI.TopicTag topic,
            TranslationGameUI.Difficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            PromptAsset optionalOverride = null)
        {
            var subs = BuildFreeGenerationSubstitutions(topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFreeGenerationTemplate, subs);
        }

        public static string BuildFromSource(
            string sourceText,
            TranslationGameUI.TopicTag topic,
            TranslationGameUI.Difficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            PromptAsset optionalOverride = null)
        {
            var subs = BuildFromSourceSubstitutions(sourceText, topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFromSourceTemplate, subs);
        }

        // ── Substitutions ───────────────────────────────────────────────

        private static Dictionary<string, string> BuildFreeGenerationSubstitutions(
            TranslationGameUI.TopicTag topic, TranslationGameUI.Difficulty difficulty,
            int attempt, string previousError, string previousRaw) =>
            new Dictionary<string, string>
            {
                { "Topic",           topic.ToString().ToLowerInvariant() },
                { "Difficulty",      difficulty.ToString().ToLowerInvariant() },
                { "WordTarget",      WordTargetFor(difficulty).ToString() },
                { "DistractorCount", DistractorCountFor(difficulty).ToString() },
                { "RetryReminder",   BuildRetryReminder(attempt, previousError, previousRaw) }
            };

        private static Dictionary<string, string> BuildFromSourceSubstitutions(
            string sourceText, TranslationGameUI.TopicTag topic, TranslationGameUI.Difficulty difficulty,
            int attempt, string previousError, string previousRaw) =>
            new Dictionary<string, string>
            {
                { "SourceText",      TranslationPuzzleTextParser.NormalizeSourceText(sourceText) },
                { "Topic",           topic.ToString().ToLowerInvariant() },
                { "Difficulty",      difficulty.ToString().ToLowerInvariant() },
                { "DistractorCount", DistractorCountFor(difficulty).ToString() },
                { "RetryReminder",   BuildRetryReminder(attempt, previousError, previousRaw) }
            };

        private static string RenderTemplate(
            PromptAsset optionalOverride, string defaultTemplate, IReadOnlyDictionary<string, string> subs)
        {
            if (optionalOverride != null && !string.IsNullOrWhiteSpace(optionalOverride.Template))
                return PromptTemplateRenderer.Render(optionalOverride, subs);
            return PromptTemplateRenderer.Render(defaultTemplate, subs);
        }

        private static string BuildRetryReminder(int attempt, string previousError, string previousRaw)
        {
            if (attempt <= 1) return "";

            string raw = string.IsNullOrWhiteSpace(previousRaw)
                ? "(empty output)"
                : previousRaw.Trim();
            if (raw.Length > 240)
                raw = raw.Substring(0, 240);

            return
                "\nPrevious attempt failed.\n" +
                $"Error: {previousError}\n" +
                $"Previous output: {raw}\n" +
                "This time you must include the TRANSLATION= line.\n";
        }
    }
}
