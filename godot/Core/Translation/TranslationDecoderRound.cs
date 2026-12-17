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
        /// <summary>DECODE with a wrong answer.</summary>
        WrongAnswer,
        /// <summary>The tracer reached zero before DECODE.</summary>
        TracedOut,
    }

    /// <summary>
    /// The decoder's round rules, free of the engine. A failed round (or a failed request) can
    /// be retried or swapped for a new signal, so the player is never left on a screen with
    /// nothing to press; closing abandons the round, and a puzzle that arrives afterwards is refused.
    /// </summary>
    public sealed class TranslationDecoderRound
    {
        public TranslationDecoderPhase Phase { get; private set; } = TranslationDecoderPhase.Idle;

        /// <summary>The puzzle on the board, kept through its result so it can be retried.</summary>
        public TranslationPuzzle Puzzle { get; private set; }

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
            Phase = TranslationDecoderPhase.Solving;
            return true;
        }

        /// <summary>Ends the round on DECODE. False (and no change) when nothing is being solved.</summary>
        public bool Check(bool correct)
        {
            if (!IsSolving) return false;
            Phase = correct ? TranslationDecoderPhase.Decoded : TranslationDecoderPhase.WrongAnswer;
            return true;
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
            Phase = TranslationDecoderPhase.Idle;
        }

        /// <summary>Back to solving the same puzzle after a failure.</summary>
        public bool Retry()
        {
            if (!CanRetry) return false;
            Phase = TranslationDecoderPhase.Solving;
            return true;
        }

        private static bool HasWords(TranslationPuzzle puzzle) =>
            puzzle?.correct_words != null && puzzle.correct_words.Length > 0;
    }
}
