using System.Collections.Generic;
using G3MM4.Prompts;

namespace G3MM4.Translation
{
    /// <summary>
    /// Pure text builders for the plaintext translation puzzle prompts.
    /// Both templates ("free generation" — model picks the source; "from
    /// source" — model translates text already visible in-game) are exposed
    /// as constants so a designer can seed a <c>PromptAsset</c> from
    /// them and iterate the prose without recompiling.
    /// </summary>
    public static class TranslationPromptBuilder
    {
        // ── Difficulty-driven constants ─────────────────────────────────

        public static int WordTargetFor(TranslationDifficulty difficulty) => difficulty switch
        {
            TranslationDifficulty.Easy   => 5,
            TranslationDifficulty.Medium => 8,
            TranslationDifficulty.Hard   => 12,
            _ => 8
        };

        public static int DistractorCountFor(TranslationDifficulty difficulty) => difficulty switch
        {
            TranslationDifficulty.Easy   => 2,
            TranslationDifficulty.Medium => 4,
            TranslationDifficulty.Hard   => 6,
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

        // Same shape as the Spanish one, for the same reason: with the source as a SOURCE= output
        // line and a topic tag, gemma4:e2b replaced it with an invented sentence about a third of
        // the time (2026-12-17: the tiles then belonged to a sentence the player never saw).
        public const string DefaultFromSourceTemplate =
            "Translate this English text into natural Spanish.\n" +
            "English: {SourceText}\n" +
            "Then give exactly {DistractorCount} Spanish distractor words (common learner mistakes) that do not appear in your translation.\n" +
            "{RetryReminder}" +
            "Output exactly these two lines, with no JSON, no markdown, no commentary:\n" +
            "TRANSLATION=<the Spanish translation of the English text>\n" +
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
            TranslationTopicTag topic,
            TranslationDifficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            IPromptAsset optionalOverride = null)
        {
            var subs = BuildFromSourceSubstitutions(sourceText, topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFromSpanishTemplate, subs);
        }

        public static string BuildFreeGeneration(
            TranslationTopicTag topic,
            TranslationDifficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            IPromptAsset optionalOverride = null)
        {
            var subs = BuildFreeGenerationSubstitutions(topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFreeGenerationTemplate, subs);
        }

        public static string BuildFromSource(
            string sourceText,
            TranslationTopicTag topic,
            TranslationDifficulty difficulty,
            int attempt = 1,
            string previousError = "",
            string previousRaw = "",
            IPromptAsset optionalOverride = null)
        {
            var subs = BuildFromSourceSubstitutions(sourceText, topic, difficulty, attempt, previousError, previousRaw);
            return RenderTemplate(optionalOverride, DefaultFromSourceTemplate, subs);
        }

        // ── Substitutions ───────────────────────────────────────────────

        private static Dictionary<string, string> BuildFreeGenerationSubstitutions(
            TranslationTopicTag topic, TranslationDifficulty difficulty,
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
            string sourceText, TranslationTopicTag topic, TranslationDifficulty difficulty,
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
            IPromptAsset optionalOverride, string defaultTemplate, IReadOnlyDictionary<string, string> subs)
        {
            if (optionalOverride != null && !string.IsNullOrWhiteSpace(optionalOverride.Template))
                return PromptTemplateRenderer.Render(optionalOverride.BuildRaw(), subs);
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
