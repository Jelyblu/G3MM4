using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    public enum TranslationCheckOutcome
    {
        /// <summary>Nothing was being solved.</summary>
        Ignored,
        /// <summary>Empty slots left: no attempt is spent.</summary>
        Incomplete,
        /// <summary>The same wrong answer as the last check (a double press): no attempt is spent.</summary>
        Unchanged,
        Decoded,
        /// <summary>Wrong, with attempts left: the round goes on with a hint.</summary>
        Hint,
        /// <summary>Wrong on the last attempt: the round ends.</summary>
        Failed,
    }

    /// <summary>
    /// What one DESCIFRAR press found and what the board should do about it: which slots hold the
    /// right word (they lock), which slot gets its word revealed, and whether the player had every
    /// right word in another order (a valid Spanish order the decoder cannot accept, so the hint
    /// must not call the words wrong).
    /// </summary>
    public sealed class TranslationDecoderCheck
    {
        public static readonly TranslationDecoderCheck Ignored = new(TranslationCheckOutcome.Ignored);

        public TranslationCheckOutcome Outcome { get; }
        /// <summary>One flag per answer slot: true when it holds the right word for its position.</summary>
        public bool[] Matches { get; private init; } = Array.Empty<bool>();
        public int MissingSlots { get; private init; }
        /// <summary>The slot whose right word the hint puts in place, or -1.</summary>
        public int RevealIndex { get; private init; } = -1;
        public bool RightWordsWrongOrder { get; private init; }
        public int AttemptsLeft { get; private init; }

        private TranslationDecoderCheck(TranslationCheckOutcome outcome) => Outcome = outcome;

        public static TranslationDecoderCheck Incomplete(int missing) =>
            new(TranslationCheckOutcome.Incomplete) { MissingSlots = missing };

        public static TranslationDecoderCheck Unchanged(int attemptsLeft) =>
            new(TranslationCheckOutcome.Unchanged) { AttemptsLeft = attemptsLeft };

        public static TranslationDecoderCheck Decoded(bool[] matches) =>
            new(TranslationCheckOutcome.Decoded) { Matches = matches };

        public static TranslationDecoderCheck Failed(bool[] matches, bool rightWordsWrongOrder) =>
            new(TranslationCheckOutcome.Failed) { Matches = matches, RightWordsWrongOrder = rightWordsWrongOrder };

        public static TranslationDecoderCheck Hint(bool[] matches, int revealIndex, bool rightWordsWrongOrder, int attemptsLeft) =>
            new(TranslationCheckOutcome.Hint)
            {
                Matches = matches,
                RevealIndex = revealIndex,
                RightWordsWrongOrder = rightWordsWrongOrder,
                AttemptsLeft = attemptsLeft,
            };

        /// <summary>Empty slots in an answer of <paramref name="slotCount"/> slots (null or blank counts as empty).</summary>
        public static int CountMissing(IReadOnlyList<string> answer, int slotCount)
        {
            int filled = 0;
            for (int i = 0; i < slotCount && answer != null && i < answer.Count; i++)
                if (!string.IsNullOrWhiteSpace(answer[i])) filled++;
            return slotCount - filled;
        }

        /// <summary>The first slot without its right word, or -1 when every slot matches.</summary>
        public static int FirstMismatch(bool[] matches)
        {
            for (int i = 0; i < matches.Length; i++)
                if (!matches[i]) return i;
            return -1;
        }
    }
}
