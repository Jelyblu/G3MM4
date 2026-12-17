using System;

namespace G3MM4.Translation
{
    /// <summary>
    /// How long the tracer gives the player for one signal: a learner has to read the English,
    /// work out the Spanish and drag every fragment, so the time grows with the answer's words,
    /// its long words, the distractors to reject and the length of the signal, then scales by
    /// difficulty and is clamped. Every number is a designer value (exported by the decoder).
    /// </summary>
    public sealed class TranslationTimeBudget
    {
        /// <summary>Orienting on a new board: seeing the slots, the bank and the buttons.</summary>
        public float BaseSeconds { get; set; } = 15f;
        /// <summary>Finding one fragment in the bank, deciding where it goes and dragging it.</summary>
        public float SecondsPerWord { get; set; } = 6f;
        /// <summary>Extra for a long answer word (conjugations, compounds): harder to recognise.</summary>
        public float SecondsPerLongWord { get; set; } = 2f;
        public int LongWordLetters { get; set; } = 8;
        /// <summary>Each distractor is a false friend or wrong tense the player has to weigh and reject.</summary>
        public float SecondsPerDistractor { get; set; } = 2f;
        /// <summary>Reading the signal in a second language, about 10 characters a second.</summary>
        public float ReadingSecondsPerChar { get; set; } = 0.1f;
        public float EasyMultiplier { get; set; } = 1.3f;
        public float MediumMultiplier { get; set; } = 1f;
        public float HardMultiplier { get; set; } = 0.8f;
        public float MinSeconds { get; set; } = 45f;
        /// <summary>
        /// Only a guard against absurd puzzles: the longest signal the decoder takes (500 characters,
        /// about 85 words, like the Case02/03 briefings) needs about 590 s on Medium.
        /// </summary>
        public float MaxSeconds { get; set; } = 600f;

        public float SecondsFor(TranslationPuzzle puzzle, TranslationDifficulty difficulty)
        {
            string[] answer = puzzle?.correct_words ?? Array.Empty<string>();
            int longWords = 0;
            foreach (string word in answer)
                if (Letters(word) >= LongWordLetters) longWords++;
            int distractors = puzzle?.distractor_words?.Length ?? 0;
            int sourceChars = puzzle?.source_text?.Trim().Length ?? 0;

            float seconds = BaseSeconds + SecondsPerWord * answer.Length + SecondsPerLongWord * longWords
                + SecondsPerDistractor * distractors + ReadingSecondsPerChar * sourceChars;
            seconds *= MultiplierFor(difficulty);
            float min = Math.Max(1f, MinSeconds);
            return Math.Clamp(seconds, min, Math.Max(min, MaxSeconds));
        }

        private float MultiplierFor(TranslationDifficulty difficulty) => difficulty switch
        {
            TranslationDifficulty.Easy => EasyMultiplier,
            TranslationDifficulty.Hard => HardMultiplier,
            _ => MediumMultiplier,
        };

        private static int Letters(string word)
        {
            int count = 0;
            foreach (char c in word ?? "")
                if (char.IsLetter(c)) count++;
            return count;
        }
    }
}
