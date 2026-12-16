using System;
using System.Collections.Generic;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>One candidate line in Easy mode and whether it is the good one.</summary>
    public readonly struct InterrogationPhraseOption
    {
        public readonly string Text;
        public readonly bool IsGood;

        public InterrogationPhraseOption(string text, bool isGood)
        {
            Text = text;
            IsGood = isGood;
        }
    }

    /// <summary>
    /// Reads the KEY=value lines written by the assist prompts. Lenient
    /// about case, bullets and quotes, because small models decorate them.
    /// </summary>
    public static class InterrogationAssistParser
    {
        private static readonly char[] LineTrim = { ' ', '-', '*', '`', '"', '\'', '\t' };
        private static readonly char[] ValueTrim = { ' ', '"', '\'', '`', '<', '>', '\t' };

        /// <summary>Returns GOOD first, then the flawed lines. Throws when GOOD or every flawed line is missing.</summary>
        public static List<InterrogationPhraseOption> ParsePhrases(string raw)
        {
            string good = Tagged(raw, "GOOD");
            string wrong1 = Tagged(raw, "WRONG1");
            string wrong2 = Tagged(raw, "WRONG2");

            if (string.IsNullOrEmpty(good))
                throw new FormatException("Assist output had no GOOD= line.");

            var options = new List<InterrogationPhraseOption> { new InterrogationPhraseOption(good, true) };
            AddDistinct(options, wrong1);
            AddDistinct(options, wrong2);
            if (options.Count < 2)
                throw new FormatException("Assist output had no usable WRONG1=/WRONG2= line.");
            return options;
        }

        /// <summary>Distinct words in model order, without punctuation. Throws when none are usable.</summary>
        public static List<string> ParseWords(string raw, int maxWords)
        {
            string line = Tagged(raw, "WORDS");
            if (string.IsNullOrEmpty(line))
                throw new FormatException("Assist output had no WORDS= line.");

            var words = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in line.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string word = part.Trim(ValueTrim).Trim('.', '!', '?');
                if (word.Length == 0 || word.Contains(" ") || !seen.Add(word)) continue;
                words.Add(word);
                if (words.Count >= maxWords) break;
            }
            if (words.Count == 0)
                throw new FormatException("Assist WORDS= line had no usable words.");
            return words;
        }

        private static void AddDistinct(List<InterrogationPhraseOption> options, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var o in options)
                if (string.Equals(o.Text, text, StringComparison.OrdinalIgnoreCase)) return;
            options.Add(new InterrogationPhraseOption(text, false));
        }

        private static string Tagged(string raw, string tag)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            foreach (string rawLine in raw.Replace("\r", "").Split('\n'))
            {
                string line = rawLine.Trim(LineTrim);
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim(LineTrim);
                if (!string.Equals(key, tag, StringComparison.OrdinalIgnoreCase)) continue;
                return line.Substring(eq + 1).Trim(ValueTrim);
            }
            return "";
        }
    }
}
