using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    /// <summary>Where one decoder round stands. The last three are end states.</summary>
    public enum TranslationDecoderPhase
    {
        /// <summary>No puzzle on the board: never opened, or the request failed.</summary>
        Idle,
        Loading,
        /// <summary>A puzzle is on the board and the tracer runs.</summary>
        Solving,
        Decoded,
        /// <summary>DECODE with a wrong answer on the last attempt.</summary>
        WrongAnswer,
        /// <summary>The tracer reached zero before DECODE.</summary>
        TracedOut,
    }

    /// <summary>
    /// The decoder's round rules, free of the engine. A wrong DECODE does not end the round: it
    /// spends one of <see cref="MaxWrongAttempts"/> and gives a hint (see <see cref="Check"/>); the
    /// round fails on the last wrong attempt or when the tracer runs out. A failed round (or a failed
    /// request) can be retried or swapped for a new signal, so the player is never left on a screen
    /// with nothing to press; closing abandons the round, and a puzzle that arrives afterwards is refused.
    /// </summary>
    public sealed class TranslationDecoderRound
    {
        public TranslationDecoderPhase Phase { get; private set; } = TranslationDecoderPhase.Idle;

        /// <summary>The puzzle on the board, kept through its result so it can be retried.</summary>
        public TranslationPuzzle Puzzle { get; private set; }

        /// <summary>Wrong DECODEs allowed per round; the last one ends it. At least 1.</summary>
        public int MaxWrongAttempts { get; set; } = 4;

        /// <summary>From this wrong attempt on, each hint also puts one right word in place.</summary>
        public int RevealFromWrongAttempt { get; set; } = 2;

        public int WrongAttempts { get; private set; }

        private string[] _lastWrong;

        public int AttemptsLeft => Math.Max(0, Math.Max(1, MaxWrongAttempts) - WrongAttempts);

        public bool IsSolving => Phase == TranslationDecoderPhase.Solving;

        public bool IsOver => Phase is TranslationDecoderPhase.Decoded
            or TranslationDecoderPhase.WrongAnswer or TranslationDecoderPhase.TracedOut;

        public bool IsFailure => Phase is TranslationDecoderPhase.WrongAnswer or TranslationDecoderPhase.TracedOut;

        public bool CanRetry => IsFailure && HasWords(Puzzle);

        /// <summary>A new signal is refused only while one is already being generated.</summary>
        public bool CanRequestNew => Phase != TranslationDecoderPhase.Loading;

        public bool CanCheck => IsSolving;

        public void BeginLoading() => Phase = TranslationDecoderPhase.Loading;

        /// <summary>The request ended without a puzzle (error, cancel, engine not ready).</summary>
        public void LoadFailed()
        {
            if (Phase != TranslationDecoderPhase.Loading) return;
            Puzzle = null;
            Phase = TranslationDecoderPhase.Idle;
        }

        /// <summary>
        /// Puts the requested puzzle on the board. Refused unless a request is pending, so a reply
        /// that outlived its request (the decoder was closed meanwhile) never reaches the board.
        /// A puzzle without answer words cannot be played.
        /// </summary>
        public bool Start(TranslationPuzzle puzzle)
        {
            if (Phase != TranslationDecoderPhase.Loading) return false;
            if (!HasWords(puzzle))
            {
                Puzzle = null;
                Phase = TranslationDecoderPhase.Idle;
                return false;
            }
            Puzzle = puzzle;
            WrongAttempts = 0;
            _lastWrong = null;
            Phase = TranslationDecoderPhase.Solving;
            return true;
        }

        /// <summary>
        /// DECODE with the words of the answer slots, in order (empty slots null or blank). With empty
        /// slots nothing is spent; right ends the round; wrong spends an attempt and returns the hint,
        /// or ends the round on the last one. Ignored when nothing is being solved.
        /// </summary>
        public TranslationDecoderCheck Check(IReadOnlyList<string> answer)
        {
            if (!IsSolving) return TranslationDecoderCheck.Ignored;
            string[] correct = Puzzle.correct_words;
            int missing = TranslationDecoderCheck.CountMissing(answer, correct.Length);
            if (missing > 0) return TranslationDecoderCheck.Incomplete(missing);

            bool[] matches = TranslationAnswerCheck.AnswerMatches(answer, correct);
            if (TranslationAnswerCheck.IsAnswerCorrect(answer, correct))
            {
                Phase = TranslationDecoderPhase.Decoded;
                return TranslationDecoderCheck.Decoded(matches);
            }

            if (SameAnswer(answer, _lastWrong)) return TranslationDecoderCheck.Unchanged(AttemptsLeft);
            _lastWrong = new string[answer.Count];
            for (int i = 0; i < answer.Count; i++) _lastWrong[i] = answer[i];
            WrongAttempts++;
            bool reordered = TranslationAnswerCheck.SameWords(answer, correct);
            if (AttemptsLeft == 0)
            {
                Phase = TranslationDecoderPhase.WrongAnswer;
                return TranslationDecoderCheck.Failed(matches, reordered);
            }
            int reveal = WrongAttempts >= RevealFromWrongAttempt ? TranslationDecoderCheck.FirstMismatch(matches) : -1;
            return TranslationDecoderCheck.Hint(matches, reveal, reordered, AttemptsLeft);
        }

        /// <summary>Ends the round when the tracer runs out. False when nothing is being solved.</summary>
        public bool TimeUp()
        {
            if (!IsSolving) return false;
            Phase = TranslationDecoderPhase.TracedOut;
            return true;
        }

        /// <summary>The decoder was closed: whatever was pending or on the board is dropped.</summary>
        public void Abandon()
        {
            Puzzle = null;
            WrongAttempts = 0;
            _lastWrong = null;
            Phase = TranslationDecoderPhase.Idle;
        }

        /// <summary>Back to solving the same puzzle after a failure.</summary>
        public bool Retry()
        {
            if (!CanRetry) return false;
            WrongAttempts = 0;
            _lastWrong = null;
            Phase = TranslationDecoderPhase.Solving;
            return true;
        }

        private static bool SameAnswer(IReadOnlyList<string> a, string[] b)
        {
            if (b == null || a.Count != b.Length) return false;
            for (int i = 0; i < b.Length; i++)
                if (!string.Equals(a[i] ?? "", b[i] ?? "", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        private static bool HasWords(TranslationPuzzle puzzle) =>
            puzzle?.correct_words != null && puzzle.correct_words.Length > 0;
    }
}
