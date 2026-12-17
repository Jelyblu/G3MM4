using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    public static class TranslationPuzzleTextParser
    {
        public static TranslationPuzzle Parse(
            string raw,
            string requestedSource,
            TranslationDifficulty difficulty,
            TranslationTopicTag topic)
        {
            string normalizedRaw = string.IsNullOrWhiteSpace(raw)
                ? ""
                : raw.Trim();

            string source = string.IsNullOrWhiteSpace(requestedSource)
                ? ExtractTaggedLine(normalizedRaw, "SOURCE")
                : NormalizeSourceText(requestedSource);
            // A model that echoes a different SOURCE= translated something else: retry, never show it.
            string echoed = ExtractTaggedLine(normalizedRaw, "SOURCE");
            if (!string.IsNullOrWhiteSpace(requestedSource) && !string.IsNullOrWhiteSpace(echoed)
                && !string.Equals(NormalizeSourceText(echoed), source, StringComparison.OrdinalIgnoreCase))
                throw new FormatException($"Translation model replaced the source text. Output: {normalizedRaw}");

            string translation = ExtractTaggedLine(normalizedRaw, "TRANSLATION");
            string distractors = ExtractTaggedLine(normalizedRaw, "DISTRACTORS");

            if (string.IsNullOrWhiteSpace(translation))
                translation = TryUseUntaggedTranslation(normalizedRaw, requestedSource);

            if (string.IsNullOrWhiteSpace(translation))
                throw new FormatException($"Translation model output did not include TRANSLATION=. Output: {normalizedRaw}");

            if (string.IsNullOrWhiteSpace(source))
                source = "Intercepted text";

            string[] correctWords = SplitSentenceIntoTokens(translation);
            string[] distractorWords = SplitDistractors(distractors, correctWords);

            if (correctWords.Length < 1)
                throw new FormatException($"Translation model output did not contain usable Spanish words. Output: {normalizedRaw}");

            return new TranslationPuzzle
            {
                source_text = source,
                correct_words = correctWords,
                distractor_words = distractorWords,
                difficulty = difficulty.ToString().ToLowerInvariant(),
                topic_tag = topic.ToString().ToLowerInvariant()
            };
        }

        public static string NormalizeSourceText(string sourceText)
        {
            string normalized = string.IsNullOrWhiteSpace(sourceText)
                ? ""
                : sourceText.Replace("\r", " ").Replace("\n", " ").Trim();

            while (normalized.Contains("  "))
                normalized = normalized.Replace("  ", " ");

            return normalized.Length <= 500 ? normalized : normalized.Substring(0, 500).Trim();
        }

        private static string ExtractTaggedLine(string raw, string tag)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "";

            string equalsPrefix = tag + "=";
            string colonPrefix = tag + ":";
            string[] lines = raw.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim().Trim('-', '*', '`', ' ');
                if (line.StartsWith(equalsPrefix, StringComparison.OrdinalIgnoreCase))
                    return CleanTaggedValue(line.Substring(equalsPrefix.Length));
                if (line.StartsWith(colonPrefix, StringComparison.OrdinalIgnoreCase))
                    return CleanTaggedValue(line.Substring(colonPrefix.Length));
            }

            return "";
        }

        private static string CleanTaggedValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";

            return value.Trim().Trim('"', '\'', '`', '<', '>');
        }

        private static string TryUseUntaggedTranslation(string raw, string requestedSource)
        {
            if (string.IsNullOrWhiteSpace(raw) || string.IsNullOrWhiteSpace(requestedSource))
                return "";

            string cleaned = raw.Trim();
            if (cleaned.Contains("SOURCE", StringComparison.OrdinalIgnoreCase) ||
                cleaned.Contains("DISTRACTORS", StringComparison.OrdinalIgnoreCase))
            {
                return "";
            }

            string[] lines = cleaned.Replace("\r", "").Split('\n');
            if (lines.Length == 1 && !string.Equals(lines[0].Trim(), requestedSource.Trim(), StringComparison.OrdinalIgnoreCase))
                return lines[0].Trim();

            return "";
        }

        private static string[] SplitSentenceIntoTokens(string sentence)
        {
            if (string.IsNullOrWhiteSpace(sentence))
                return Array.Empty<string>();

            return sentence.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static string[] SplitDistractors(string distractors, string[] correctWords)
        {
            if (string.IsNullOrWhiteSpace(distractors))
                return Array.Empty<string>();

            var correct = new HashSet<string>(correctWords, StringComparer.OrdinalIgnoreCase);
            var unique = new List<string>();
            string[] parts = distractors.Split(new[] { ',', ';', ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < parts.Length; i++)
            {
                string word = parts[i].Trim();
                if (word.Length == 0 || correct.Contains(word) || unique.Contains(word))
                    continue;

                unique.Add(word);
            }

            return unique.ToArray();
        }
    }
}
