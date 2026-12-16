using System.Collections.Generic;
using System.Text;
using G3MM4.Prompts;

namespace G3MM4.Interrogation
{
    /// <summary>
    /// Prompts that ask the model for the help shown in Easy (three candidate
    /// lines) and Medium (a word bank). Plaintext KEY=value lines instead of
    /// JSON because the small model groups JSON arrays inconsistently
    /// (same reason as the translation puzzle).
    /// </summary>
    public static class InterrogationAssistPromptBuilder
    {
        public const int MaxHistoryLines = 6;

        public const string DefaultPhraseOptionsTemplate =
            "You help a Spanish speaker learn English by playing a robot detective, G3MM4, who is interrogating {NPC}.\n" +
            "About {NPC}: {NpcBio}\n" +
            "Recent conversation:\n{History}\n" +
            "Write three different lines G3MM4 could say next to {NPC}, in English, at most 14 words each.\n" +
            "GOOD: correct, natural English and a smart, respectful question that moves the interrogation forward.\n" +
            "WRONG1: a reasonable question but with one clear English grammar mistake (verb tense, word order or a missing word).\n" +
            "WRONG2: correct English but a bad tactic: rude, threatening or off-topic.\n" +
            "{RetryReminder}" +
            "Output exactly these three lines, with no numbering, no markdown and no commentary:\n" +
            "GOOD=<line>\nWRONG1=<line>\nWRONG2=<line>";

        public const string DefaultWordBankTemplate =
            "You help a Spanish speaker learn English by playing a robot detective, G3MM4, who is interrogating {NPC}.\n" +
            "About {NPC}: {NpcBio}\n" +
            "Recent conversation:\n{History}\n" +
            "List {WordCount} single English words G3MM4 could combine to write a good next question to {NPC}. " +
            "Mix verbs, nouns, pronouns and small words such as did, where, who, the.\n" +
            "{RetryReminder}" +
            "Output exactly one line, with no commentary:\n" +
            "WORDS=<comma separated words>";

        public static string BuildPhraseOptions(
            string npcName, string npcBio, IReadOnlyList<string> history,
            int attempt = 1, IPromptAsset optionalOverride = null) =>
            Render(optionalOverride, DefaultPhraseOptionsTemplate,
                Substitutions(npcName, npcBio, history, attempt, 0));

        public static string BuildWordBank(
            string npcName, string npcBio, IReadOnlyList<string> history, int wordCount,
            int attempt = 1, IPromptAsset optionalOverride = null) =>
            Render(optionalOverride, DefaultWordBankTemplate,
                Substitutions(npcName, npcBio, history, attempt, wordCount));

        public static string FormatHistory(IReadOnlyList<string> history)
        {
            if (history == null || history.Count == 0)
                return "(nothing yet: this is G3MM4's opening line)";

            // "\n" spelled out: Unity's AppendLine wrote it on its targets (Android, Linux).
            var sb = new StringBuilder();
            int start = history.Count > MaxHistoryLines ? history.Count - MaxHistoryLines : 0;
            for (int i = start; i < history.Count; i++)
                sb.Append(history[i]).Append('\n');
            return sb.ToString().TrimEnd();
        }

        private static Dictionary<string, string> Substitutions(
            string npcName, string npcBio, IReadOnlyList<string> history, int attempt, int wordCount) =>
            new Dictionary<string, string>
            {
                { "NPC", string.IsNullOrWhiteSpace(npcName) ? "the suspect" : npcName },
                { "NpcBio", string.IsNullOrWhiteSpace(npcBio) ? "a wary suspect in a cyberpunk city." : npcBio.Trim() },
                { "History", FormatHistory(history) },
                { "WordCount", wordCount.ToString() },
                { "RetryReminder", attempt > 1
                    ? "Your previous answer did not follow the format. Use the exact KEY=value lines below.\n"
                    : "" }
            };

        private static string Render(IPromptAsset optionalOverride, string fallback, IReadOnlyDictionary<string, string> subs)
        {
            if (optionalOverride != null && !string.IsNullOrWhiteSpace(optionalOverride.Template))
                return PromptTemplateRenderer.Render(optionalOverride, subs);
            return PromptTemplateRenderer.Render(fallback, subs);
        }
    }
}
