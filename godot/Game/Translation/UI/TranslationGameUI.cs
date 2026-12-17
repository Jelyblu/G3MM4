using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Game.Inference;
using G3MM4.Game.Shared;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// UI controller for the Translation minigame, on the decoder's CanvasLayer.
    /// Delegates prompts and LLM calls (<see cref="TranslationPuzzleRequester"/>), the round
    /// rules (<see cref="TranslationDecoderRound"/>), the board, timer, scoring and visibility.
    /// Requesting a puzzle lives in <c>TranslationGameUI.Generation.cs</c>.
    /// </summary>
    [GlobalClass]
    public partial class TranslationGameUI : CanvasLayer
    {
        private IInferenceEngine _engine;
        private TranslationCanvasVisibility _visibility;
        private TranslationTracerTimer _tracer;
        private TranslationPuzzleBoard _board;
        private TranslationDecoderView _view;
        private CancellationTokenSource _cts;
        private readonly TranslationDecoderRound _round = new();
        private TranslationDirection _direction = TranslationDirection.EnglishToSpanish;

        /// <summary>
        /// Raised when a round ends (right DECODE, the last wrong one, or time-out): the puzzle, its
        /// direction and whether the player got it right. A wrong DECODE that gives a hint raises nothing.
        /// </summary>
        public event Action<TranslationPuzzle, TranslationDirection, bool> PuzzleChecked;

        /// <summary>The puzzle of the current round; null once the decoder is closed or a request failed.</summary>
        public TranslationPuzzle CurrentPuzzle => _round.Puzzle;

        public TranslationDecoderPhase Phase => _round.Phase;

        /// <summary>Seconds the tracer gave the puzzle on the board (<see cref="TranslationTimeBudget"/>).</summary>
        public float TimeLimit { get; private set; }

        /// <summary>The answer slots of the puzzle on the board, in order.</summary>
        public IReadOnlyList<WordSlot> AnswerSlots => _board?.Slots ?? Array.Empty<WordSlot>();

        // ── Lifecycle ────────────────────────────────────────────────────

        public override void _EnterTree()
        {
            _tracer ??= new TranslationTracerTimer(TracerBar, TimerSafeColor, TimerDangerColor);
            _tracer.TimeExpired += OnTimeUp;
            ConnectButtons();
        }

        public override void _Ready()
        {
            _engine = InferenceEngineBase.Find(this, InferenceEngine);
            RequiredWire.Check(this, SignalWaiting, nameof(SignalWaiting));
            _visibility = new TranslationCanvasVisibility(this);
            _visibility.RepairContentTree();
            EnsureTextBinder();

            _board = new TranslationPuzzleBoard(BankZone, AnswerSlotsZone, WordTileScene, WordSlotScene);
            _view = new TranslationDecoderView(this);

            _view.Reset();
            if (HideCanvasOnReady) SetVisible(false);
        }

        public override void _Process(double delta)
        {
            if (_round.IsSolving) _tracer.Tick((float)delta);
            else if (_pending != null) TryStartPending();
        }

        public override void _ExitTree()
        {
            if (_tracer != null) _tracer.TimeExpired -= OnTimeUp;
            DisconnectButtons();
        }

        // Unity cancelled on OnDestroy; _ExitTree also runs on a reparent, which must not drop the request.
        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        // ── Public entry ────────────────────────────────────────────────

        /// <summary>Shows or hides the decoder, re-showing its content tree on show (see <see cref="TranslationCanvasVisibility"/>).</summary>
        public new void SetVisible(bool visible) => _visibility.SetVisible(visible);

        public void TranslateText(string sourceText) =>
            TranslateText(sourceText, TranslationDirection.EnglishToSpanish);

        /// <summary>
        /// Opens the decoder on <paramref name="sourceText"/>. A request still running is superseded,
        /// and if the engine is busy (another request, Marius' narration) this one waits for it.
        /// </summary>
        public void TranslateText(string sourceText, TranslationDirection direction)
        {
            if (string.IsNullOrWhiteSpace(sourceText)) return;
            SetVisible(true);
            // The launcher under the decoder must not keep the keyboard (Enter would press it again).
            GetViewport()?.GuiReleaseFocus();
            Request(sourceText, direction);
        }

        // ── Result flow ─────────────────────────────────────────────────

        // A wrong answer with attempts left is a hint and the tracer keeps running: the tension stays,
        // but one misplaced word no longer costs the whole signal.
        private void OnCheck()
        {
            if (!_round.CanCheck) return;
            var puzzle = _round.Puzzle;
            var check = _round.Check(_board.AnswerWords());
            switch (check.Outcome)
            {
                case TranslationCheckOutcome.Incomplete:
                    _view.ShowIncomplete(check.MissingSlots, _round.AttemptsLeft);
                    return;
                case TranslationCheckOutcome.Unchanged:
                    _view.ShowUnchanged(check.AttemptsLeft);
                    return;
                case TranslationCheckOutcome.Hint:
                    _board.ApplyHint(check, puzzle.correct_words);
                    // A reveal that completes the board is a win, as if DESCIFRAR had been pressed on it
                    // (a right answer spends nothing): no solved board left under a running tracer.
                    if (_board.IsSolved(puzzle.correct_words)) EndRound(_round.Check(_board.AnswerWords()));
                    else _view.ShowHint(check);
                    return;
                case TranslationCheckOutcome.Decoded:
                case TranslationCheckOutcome.Failed:
                    EndRound(check);
                    return;
            }
        }

        private void EndRound(TranslationDecoderCheck check)
        {
            var puzzle = _round.Puzzle;
            _tracer.Stop();
            _board.Interactive = false;
            _board.PaintFinal(check.Matches, puzzle.correct_words);
            _view.ShowResult(_round, check.RightWordsWrongOrder);
            PuzzleChecked?.Invoke(puzzle, _direction, check.Outcome == TranslationCheckOutcome.Decoded);
        }

        // The board shows how far the player got, like a checked answer.
        private void OnTimeUp()
        {
            if (!_round.TimeUp()) return;
            _board.Interactive = false;
            _board.PaintFinal(TranslationAnswerCheck.AnswerMatches(_board.AnswerWords(), _round.Puzzle.correct_words), _round.Puzzle.correct_words);
            _view.ShowResult(_round, false);
            PuzzleChecked?.Invoke(_round.Puzzle, _direction, false);
        }

        private void OnRetry()
        {
            if (_round.Retry()) ShowPuzzle(_round.Puzzle);
        }
    }
}
