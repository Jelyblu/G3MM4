using System;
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

        /// <summary>Raised after DECODE or time-out: the puzzle, its direction and whether the player got it right.</summary>
        public event Action<TranslationPuzzle, TranslationDirection, bool> PuzzleChecked;

        /// <summary>The puzzle of the current round; null once the decoder is closed or a request failed.</summary>
        public TranslationPuzzle CurrentPuzzle => _round.Puzzle;

        public TranslationDecoderPhase Phase => _round.Phase;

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

            _board = new TranslationPuzzleBoard(AnswerZone, BankZone, AnswerSlotsZone, WordTileScene, WordSlotScene);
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

        private void OnCheck()
        {
            if (!_round.CanCheck) return;
            _tracer.Stop();
            bool allCorrect = TranslationAnswerEvaluator.Evaluate(_round.Puzzle, AnswerZone, BankZone);
            _round.Check(allCorrect);
            _view.ShowResult(_round);
            PuzzleChecked?.Invoke(_round.Puzzle, _direction, allCorrect);
        }

        private void OnTimeUp()
        {
            if (!_round.TimeUp()) return;
            _view.ShowResult(_round);
            PuzzleChecked?.Invoke(_round.Puzzle, _direction, false);
        }

        private void OnRetry()
        {
            if (_round.Retry()) ShowPuzzle(_round.Puzzle);
        }
    }
}
