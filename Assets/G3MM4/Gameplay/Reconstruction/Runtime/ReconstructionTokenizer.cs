using System;
using System.Collections.Generic;
using System.Text;

namespace G3MM4.Gameplay.Reconstruction.Runtime
{
    /// <summary>
    /// Splits English sentences into word tiles and compares tiles ignoring
    /// case and surrounding punctuation. Pure functions so EditMode tests can
    /// cover them without a scene.
    /// </summary>
    public static class ReconstructionTokenizer
    {
        private static readonly char[] Whitespace = { ' ', '\t', '\n', '\r' };
        private const string EdgePunctuation = ".,!?;:\"“”()[]";

        /// <summary>Words of the sentence with edge punctuation removed. Apostrophes inside a word ("didn't") are kept.</summary>
        public static List<string> Tokenize(string sentence)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(sentence))
                return tokens;

            foreach (string raw in sentence.Split(Whitespace, StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = raw.Trim(EdgePunctuation.ToCharArray());
                if (trimmed.Length > 0)
                    tokens.Add(trimmed);
            }
            return tokens;
        }

        /// <summary>Comparison key for a tile: no edge punctuation, lowercase.</summary>
        public static string Normalize(string token)
        {
            if (string.IsNullOrEmpty(token))
                return string.Empty;
            return token.Trim().Trim(EdgePunctuation.ToCharArray()).ToLowerInvariant();
        }

        public static bool SameWord(string a, string b) =>
            string.Equals(Normalize(a), Normalize(b), StringComparison.Ordinal);

        /// <summary>
        /// Joins tiles into a displayable sentence: capitalised first letter
        /// and a closing full stop. The hologram replays exactly this text,
        /// so a wrong order produces the absurd scene the GDD asks for.
        /// </summary>
        public static string Render(IReadOnlyList<string> words)
        {
            if (words == null || words.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();
            for (int i = 0; i < words.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(words[i])) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(words[i].Trim());
            }
            if (sb.Length == 0)
                return string.Empty;

            sb[0] = char.ToUpperInvariant(sb[0]);
            char last = sb[sb.Length - 1];
            if (last != '.' && last != '!' && last != '?')
                sb.Append('.');
            return sb.ToString();
        }
    }
}
