using System.Collections.Generic;

namespace G3MM4.Gameplay.Reconstruction.Runtime
{
    /// <summary>
    /// Scores the player's word order against every accepted sentence and
    /// reports against the closest one, so feedback ("4/6 in place") points at
    /// the sentence the player was actually building.
    /// </summary>
    public static class ReconstructionEvaluator
    {
        public static ReconstructionResult Evaluate(
            IReadOnlyList<string> playerWords,
            IReadOnlyList<string> acceptedSentences,
            IReadOnlyList<string> trapWords)
        {
            var player = playerWords ?? new List<string>();

            List<string> best = null;
            string bestSentence = null;
            int bestMatches = -1;
            bool anyExact = false;

            if (acceptedSentences != null)
            {
                foreach (string sentence in acceptedSentences)
                {
                    List<string> expected = ReconstructionTokenizer.Tokenize(sentence);
                    if (expected.Count == 0) continue;

                    int matches = CountPositionMatches(player, expected);
                    bool exact = matches == expected.Count && player.Count == expected.Count;
                    if (exact && !anyExact || (!anyExact && matches > bestMatches))
                    {
                        best = expected;
                        bestSentence = sentence;
                        bestMatches = matches;
                        anyExact = exact;
                    }
                }
            }

            if (best == null)
                return new ReconstructionResult(false, 0, 0, new bool[player.Count], new string[0], string.Empty);

            var flags = new bool[player.Count];
            for (int i = 0; i < player.Count; i++)
                flags[i] = i < best.Count && ReconstructionTokenizer.SameWord(player[i], best[i]);

            return new ReconstructionResult(anyExact, bestMatches, best.Count, flags,
                FindTrapWords(player, best, trapWords), bestSentence);
        }

        private static int CountPositionMatches(IReadOnlyList<string> player, List<string> expected)
        {
            int matches = 0;
            int n = player.Count < expected.Count ? player.Count : expected.Count;
            for (int i = 0; i < n; i++)
            {
                if (ReconstructionTokenizer.SameWord(player[i], expected[i]))
                    matches++;
            }
            return matches;
        }

        // A word counts as a trap only if the real sentence doesn't need it,
        // so a designer listing "the" as a trap can't punish a correct answer.
        private static string[] FindTrapWords(IReadOnlyList<string> player, List<string> expected,
            IReadOnlyList<string> trapWords)
        {
            if (trapWords == null || trapWords.Count == 0)
                return new string[0];

            var needed = new HashSet<string>();
            foreach (string w in expected) needed.Add(ReconstructionTokenizer.Normalize(w));

            var traps = new HashSet<string>();
            foreach (string t in trapWords)
            {
                string key = ReconstructionTokenizer.Normalize(t);
                if (key.Length > 0 && !needed.Contains(key)) traps.Add(key);
            }

            var used = new List<string>();
            foreach (string w in player)
            {
                if (traps.Contains(ReconstructionTokenizer.Normalize(w)))
                    used.Add(w);
            }
            return used.ToArray();
        }
    }
}
