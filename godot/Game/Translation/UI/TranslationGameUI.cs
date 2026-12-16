using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Game.Prompts;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// UI controller for the Translation minigame, on the decoder's CanvasLayer.
    /// Delegates prompts and LLM calls (<see cref="TranslationPuzzleRequester"/>),
    /// the board, timer, scoring and visibility to helper classes.
    /// </summary>
    [GlobalClass]
    public partial class TranslationGameUI : CanvasLayer
    {
        public const string Group = "translation_game_ui";

        [ExportGroup("Generation Settings")]
        [Export] public TranslationTopicTag Topic { get; set; } = TranslationTopicTag.Corporate;
        [Export] public TranslationDifficulty Difficulty { get; set; } = TranslationDifficulty.Medium;
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("Prompt Overrides (optional)")]
        /// <summary>Placeholders: {Topic}, {Difficulty}, {WordTarget}, {DistractorCount}, {RetryReminder}.</summary>
        [Export] public PromptAsset FreeGenerationPromptOverride { get; set; }
        /// <summary>Placeholders: {SourceText}, {Topic}, {Difficulty}, {DistractorCount}, {RetryReminder}.</summary>
        [Export] public PromptAsset FromSourcePromptOverride { get; set; }

        [ExportGroup("Controls")]
        [Export] public StringName NewPuzzleAction { get; set; } = "translation_new_puzzle";
        [Export] public StringName CloseAction { get; set; } = "ui_cancel";
        [Export] public bool HideCanvasOnReady { get; set; }

        [ExportGroup("UI References")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label SourceLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Label ResultLabel { get; set; }
        [Export] public Label SolutionLabel { get; set; }
        [Export] public WordDropZone AnswerZone { get; set; }
        [Export] public WordDropZone BankZone { get; set; }
        [Export] public Control AnswerSlotsZone { get; set; }
        [Export] public Button CheckBtn { get; set; }
        [Export] public Button NewBtn { get; set; }
        [Export] public Control ResultPanel { get; set; }

        [ExportGroup("Scenes")]
        [Export] public PackedScene WordTileScene { get; set; }
        [Export] public PackedScene WordSlotScene { get; set; }

        [ExportGroup("Tracer Mechanic")]
        [Export] public ProgressBar TracerBar { get; set; }
        [Export] public float BaseTimeLimit { get; set; } = 30f;
        [Export] public Color TimerSafeColor { get; set; } = new(0f, 1f, 1f);
        [Export] public Color TimerDangerColor { get; set; } = new(1f, 0f, 0f);

        private IInferenceEngine _engine;
        private TranslationCanvasVisibility _visibility;
        private TranslationTracerTimer _tracer;
        private TranslationPuzzleBoard _board;
        private TranslationDecoderView _view;
        private CancellationTokenSource _cts;
        private bool _puzzleChecked;
        private TranslationDirection _direction = TranslationDirection.EnglishToSpanish;

        /// <summary>Raised after DECODE or time-out: the puzzle, its direction and whether the player got it right.</summary>
        public event Action<TranslationPuzzle, TranslationDirection, bool> PuzzleChecked;

        public TranslationPuzzle CurrentPuzzle { get; private set; }

        // ── Lifecycle ────────────────────────────────────────────────────

        public override void _EnterTree()
        {
            AddToGroup(Group);
            _tracer ??= new TranslationTracerTimer(TracerBar, TimerSafeColor, TimerDangerColor);
            _tracer.TimeExpired += OnTimeUp;
            if (CheckBtn != null) CheckBtn.Pressed += OnCheck;
            if (NewBtn != null) NewBtn.Pressed += OnNewPuzzle;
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

        public override void _UnhandledInput(InputEvent e)
        {
            if (e.IsActionPressed(CloseAction) && _visibility.IsVisible)
            {
                SetVisible(false);
                GetViewport().SetInputAsHandled();
            }
            else if (e.IsActionPressed(NewPuzzleAction) && ShouldHandleNewPuzzleHotkey())
            {
                OnNewPuzzle();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _Process(double delta)
        {
            if (!_puzzleChecked) _tracer.Tick((float)delta);
        }

        public override void _ExitTree()
        {
            if (_tracer != null) _tracer.TimeExpired -= OnTimeUp;
            if (CheckBtn != null && IsInstanceValid(CheckBtn)) CheckBtn.Pressed -= OnCheck;
            if (NewBtn != null && IsInstanceValid(NewBtn)) NewBtn.Pressed -= OnNewPuzzle;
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
            _direction = TranslationDirection.EnglishToSpanish;
            await GeneratePuzzle(null);
        }

        private async Task GeneratePuzzle(string sourceText)
        {
            SetVisible(true);
            var state = _engine?.State ?? ModelLoadState.Unloaded;
            if (state != ModelLoadState.Ready)
            {
                _view.SetStatus($"Engine not ready ({state})", TranslationLabels.Yellow);
                return;
            }
            if (_engine.IsGenerating)
            {
                _view.SetStatus("Generation in progress...", TranslationLabels.Yellow);
                return;
            }

            _puzzleChecked = false;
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
                ShowPuzzle(puzzle);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!IsInstanceValid(this)) return;
                _view.SetStatus($"Error: {ex.Message}", TranslationLabels.Red);
                GD.PushError($"[TranslationGameUI] {ex.Message}");
            }
        }

        private void ShowPuzzle(TranslationPuzzle puzzle)
        {
            if (puzzle == null) return;
            _view.ShowPuzzle(puzzle);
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
            if (CurrentPuzzle?.correct_words == null || _puzzleChecked) return;
            _puzzleChecked = true;
            _tracer.Stop();

            bool allCorrect = TranslationAnswerEvaluator.Evaluate(CurrentPuzzle, AnswerZone, BankZone);
            _view.ShowDecodeResult(allCorrect, CurrentPuzzle.correct_words);
            _view.SetCheckEnabled(false);
            PuzzleChecked?.Invoke(CurrentPuzzle, _direction, allCorrect);
        }

        private void OnTimeUp()
        {
            _puzzleChecked = true;
            _view.ShowTimeout();
            PuzzleChecked?.Invoke(CurrentPuzzle, _direction, false);
        }

        // ── Wiring helpers ──────────────────────────────────────────────

        private void EnsureTextBinder()
        {
            TranslatableTextBinder binder = null;
            foreach (Node child in GetChildren())
                if (child is TranslatableTextBinder b) binder = b;
            if (binder == null)
            {
                binder = new TranslatableTextBinder { Name = nameof(TranslatableTextBinder) };
                AddChild(binder);
            }
            binder.Configure(this);
        }

        private bool ShouldHandleNewPuzzleHotkey() =>
            IsInsideTree() && _visibility.IsCanvasActive && !TranslationCanvasVisibility.IsTextInputFocused(GetViewport());

    }
}
