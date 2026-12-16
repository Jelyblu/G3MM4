using System;
using System.Collections.Generic;

namespace G3MM4.Gameplay.Reconstruction.Runtime
{
    /// <summary>
    /// Builds the shuffled word bank: the target sentence's words plus the
    /// planted trap words. A fixed seed gives the same bank every time, which
    /// keeps tests and bug reports reproducible.
    /// </summary>
    public static class ReconstructionBankBuilder
    {
        public static List<string> Build(string targetSentence, IReadOnlyList<string> trapWords,
            bool keepFirstWordCase, int seed)
        {
            var words = ReconstructionTokenizer.Tokenize(targetSentence);
            if (words.Count > 0 && !keepFirstWordCase && !IsPronounI(words[0]))
                words[0] = words[0].ToLowerInvariant();

            var original = new List<string>(words);

            if (trapWords != null)
            {
                foreach (string trap in trapWords)
                {
                    string t = trap?.Trim();
                    if (!string.IsNullOrEmpty(t))
                        words.Add(t);
                }
            }

            Shuffle(words, new Random(seed));

            // A bank that already reads as the answer teaches nothing.
            if (words.Count > 1 && StartsWithSameOrder(words, original))
                Rotate(words);

            return words;
        }

        private static bool IsPronounI(string word) => word == "I" || word.StartsWith("I'", StringComparison.Ordinal);

        private static void Shuffle(List<string> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                string tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static bool StartsWithSameOrder(List<string> bank, List<string> original)
        {
            if (original.Count < 2) return false;
            for (int i = 0; i < original.Count; i++)
            {
                if (!string.Equals(bank[i], original[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        private static void Rotate(List<string> list)
        {
            string first = list[0];
            list.RemoveAt(0);
            list.Add(first);
        }
    }
}
