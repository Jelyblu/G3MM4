using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// UI controller for the Translation minigame, on the decoder's CanvasLayer.
    /// Delegates prompts and LLM calls (<see cref="TranslationPuzzleRequester"/>), the round
    /// rules (<see cref="TranslationDecoderRound"/>), the board, timer, scoring and visibility.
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

        public TranslationPuzzle CurrentPuzzle { get; private set; }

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
            _visibility = new TranslationCanvasVisibility(this);
            _visibility.RepairContentTree();
            EnsureTextBinder();

            _board = new TranslationPuzzleBoard(AnswerZone, BankZone, AnswerSlotsZone, WordTileScene, WordSlotScene);
            _view = new TranslationDecoderView(this);

            _view.Reset(TranslationLabels.KeyName(NewPuzzleAction));
            if (HideCanvasOnReady) SetVisible(false);
        }

        public override void _Process(double delta)
        {
            if (_round.IsSolving) _tracer.Tick((float)delta);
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

        public void TranslateText(string sourceText, TranslationDirection direction)
        {
            if (string.IsNullOrWhiteSpace(sourceText)) return;
            _direction = direction;
            SetVisible(true);
            _ = GeneratePuzzle(sourceText);
        }

        // ── Puzzle flow ─────────────────────────────────────────────────

        private async void OnNewPuzzle()
        {
            if (!_round.CanRequestNew) return;
            _direction = TranslationDirection.EnglishToSpanish;
            await GeneratePuzzle(null);
        }

        private async Task GeneratePuzzle(string sourceText)
        {
            SetVisible(true);
            var state = _engine?.State ?? ModelLoadState.Unloaded;
            if (state != ModelLoadState.Ready)
            {
                _view.SetStatus($"El motor de lenguaje no está listo ({state})", TranslationLabels.Yellow);
                return;
            }
            if (_engine.IsGenerating)
            {
                _view.SetStatus("Hay otra generación en curso...", TranslationLabels.Yellow);
                return;
            }

            _round.BeginLoading();
            _tracer.Stop();
            _board.Clear();
            _view.ShowLoading();

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            try
            {
                var requester = new TranslationPuzzleRequester(
                    _engine, Topic, Difficulty, maxAttempts: 3,
                    freeGenerationOverride: FreeGenerationPromptOverride,
                    fromSourceOverride: FromSourcePromptOverride,
                    direction: _direction);
                var puzzle = await requester.RequestAsync(sourceText, _cts.Token);
                if (!IsInstanceValid(this)) return;
                CurrentPuzzle = puzzle;
                if (!_round.Start(puzzle))
                {
                    _view.ShowEmptySignal();
                    return;
                }
                ShowPuzzle(puzzle);
            }
            catch (OperationCanceledException)
            {
                if (IsInstanceValid(this)) _round.LoadFailed();
            }
            catch (Exception ex)
            {
                if (!IsInstanceValid(this)) return;
                _round.LoadFailed();
                _view.SetStatus($"Error: {ex.Message}", TranslationLabels.Red);
                GD.PushError($"[TranslationGameUI] {ex.Message}");
            }
        }

        private void ShowPuzzle(TranslationPuzzle puzzle)
        {
            _board.Clear();
            _view.ShowPuzzle(puzzle, _direction);
            _tracer.StartCountdown(GetTimeLimit());
            _board.Show(puzzle);
            _view.SetCheckEnabled(true);
        }

        private float GetTimeLimit() => Difficulty switch
        {
            TranslationDifficulty.Easy => BaseTimeLimit * 1.5f,
            TranslationDifficulty.Medium => BaseTimeLimit,
            TranslationDifficulty.Hard => BaseTimeLimit * 0.7f,
            _ => BaseTimeLimit
        };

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
