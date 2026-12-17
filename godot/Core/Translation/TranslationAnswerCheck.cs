using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    /// <summary>
    /// Case-insensitive scoring of a translation answer, split out of Unity's
    /// <c>TranslationAnswerEvaluator</c> so the rules are testable without nodes.
    /// </summary>
    public static class TranslationAnswerCheck
    {
        public static bool IsAnswerCorrect(IReadOnlyList<string> player, IReadOnlyList<string> correct)
        {
            if (player == null || correct == null || player.Count != correct.Count) return false;
            for (int i = 0; i < player.Count; i++)
            {
                if (!string.Equals(player[i], correct[i], StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// True when the player used exactly the right words (case-insensitive, repeats counted) in any
        /// order. A wrong answer with the right words may be a valid Spanish order the decoder can't
        /// accept, since it compares with one translation word by word.
        /// </summary>
        public static bool SameWords(IReadOnlyList<string> player, IReadOnlyList<string> correct)
        {
            if (player == null || correct == null || player.Count != correct.Count) return false;
            var left = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string w in correct) left[w ?? ""] = left.GetValueOrDefault(w ?? "") + 1;
            foreach (string w in player)
            {
                if (!left.TryGetValue(w ?? "", out int n) || n == 0) return false;
                left[w ?? ""] = n - 1;
            }
            return true;
        }

        /// <summary>One flag per answer tile: true when it holds the right word for its position.</summary>
        public static bool[] AnswerMatches(IReadOnlyList<string> answerTiles, IReadOnlyList<string> correct)
        {
            var flags = new bool[answerTiles?.Count ?? 0];
            for (int i = 0; i < flags.Length; i++)
                flags[i] = correct != null && i < correct.Count &&
                    string.Equals(answerTiles[i], correct[i], StringComparison.OrdinalIgnoreCase);
            return flags;
        }

        /// <summary>One flag per tile left in the bank: true when leaving it out was right (a distractor).</summary>
        public static bool[] BankMatches(IReadOnlyList<string> bankTiles, IReadOnlyList<string> correct)
        {
            var correctSet = new HashSet<string>(correct ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var flags = new bool[bankTiles?.Count ?? 0];
            for (int i = 0; i < flags.Length; i++)
                flags[i] = !correctSet.Contains(bankTiles[i]);
            return flags;
        }
    }
}
