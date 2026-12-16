using System;
using G3MM4.Game.Translation.UI;
using G3MM4.Reconstruction;
using Godot;

namespace G3MM4.Game.Reconstruction.UI
{
    /// <summary>
    /// "Modo Simulación" panel (GDD §5.3). The player drags English words into
    /// order; on Check the hologram line replays exactly what they built, so a
    /// wrong order shows the absurd version of the crime. Raises
    /// <see cref="ReconstructionSucceeded"/> / <see cref="ReconstructionFailed"/>
    /// for case binders. Lives on the overlay's CanvasLayer; <see cref="PanelRoot"/> is hidden on ready.
    /// </summary>
    [GlobalClass]
    public partial class ReconstructionGameUI : CanvasLayer
    {
        public const string Group = "reconstruction_game_ui";

        [ExportGroup("Puzzle")]
        /// <summary>Puzzle loaded on ready when the panel is used standalone. Case binders call Open() instead.</summary>
        [Export] public ReconstructionPuzzle Puzzle { get; set; }
        [Export] public bool OpenOnStart { get; set; }
        /// <summary>0 = new shuffle every time. Any other value gives the same bank every time.</summary>
        [Export] public int ShuffleSeed { get; set; }

        [ExportGroup("Panel")]
        [Export] public Control PanelRoot { get; set; }
        [Export] public StringName CloseAction { get; set; } = "ui_cancel";

        [ExportGroup("UI References")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label InstructionLabel { get; set; }
        [Export] public Label SimulationLabel { get; set; }
        [Export] public Label VerdictLabel { get; set; }
        [Export] public WordDropZone AnswerZone { get; set; }
        [Export] public WordDropZone BankZone { get; set; }
        [Export] public Button CheckButton { get; set; }
        [Export] public Button RetryButton { get; set; }
        [Export] public Button CloseButton { get; set; }
        [Export] public PackedScene WordTileScene { get; set; }

        [ExportGroup("Tracer")]
        [Export] public ProgressBar TracerBar { get; set; }
        [Export] public Color TimerSafeColor { get; set; } = new(0f, 1f, 1f);
        [Export] public Color TimerDangerColor { get; set; } = new(1f, 0f, 0f);

        public event Action<IReconstructionPuzzle> ReconstructionSucceeded;
        public event Action<IReconstructionPuzzle> ReconstructionFailed;

        public IReconstructionPuzzle CurrentPuzzle { get; private set; }
        public bool IsOpen => PanelRoot != null && PanelRoot.Visible;

        private ReconstructionTileBoard _board;
        private TranslationTracerTimer _tracer;
        private int _failedChecks;
        private bool _finished;
        private bool _awaitingRetry;

        public override void _EnterTree()
        {
            AddToGroup(Group);
            _tracer ??= new TranslationTracerTimer(TracerBar, TimerSafeColor, TimerDangerColor);
            _tracer.TimeExpired += HandleTimeExpired;
            if (CheckButton != null) CheckButton.Pressed += Check;
            if (RetryButton != null) RetryButton.Pressed += Retry;
            if (CloseButton != null) CloseButton.Pressed += Close;
        }

        public override void _Ready()
        {
            CurrentPuzzle = Puzzle;
            _board = new ReconstructionTileBoard(AnswerZone, BankZone, WordTileScene);
            SetPanelVisible(false);
            // Unity opened in Start, after every Awake; defer so sibling nodes are ready too.
            if (OpenOnStart && Puzzle != null) Callable.From(() => Open(Puzzle)).CallDeferred();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (IsOpen && e.IsActionPressed(CloseAction))
            {
                Close();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _Process(double delta)
        {
            if (IsOpen && !_finished && !_awaitingRetry)
                _tracer.Tick((float)delta);
        }

        public override void _ExitTree()
        {
            if (_tracer != null) _tracer.TimeExpired -= HandleTimeExpired;
            if (CheckButton != null && IsInstanceValid(CheckButton)) CheckButton.Pressed -= Check;
            if (RetryButton != null && IsInstanceValid(RetryButton)) RetryButton.Pressed -= Retry;
            if (CloseButton != null && IsInstanceValid(CloseButton)) CloseButton.Pressed -= Close;
        }

        /// <summary>Signal-friendly <see cref="Open"/> for buttons that bind a puzzle resource in the editor.</summary>
        public void OpenPuzzle(ReconstructionPuzzle puzzle) => Open(puzzle);

        public void Open(IReconstructionPuzzle puzzle)
        {
            if (puzzle == null)
            {
                GD.PushWarning("[ReconstructionGameUI] Open called without a puzzle.");
                return;
            }

            CurrentPuzzle = puzzle;
            SetPanelVisible(true);
            LoadPuzzle();
        }

        public void Close()
        {
            _tracer.Stop();
            SetPanelVisible(false);
        }

        public void Check()
        {
            if (CurrentPuzzle == null || _finished || _awaitingRetry) return;

            var words = _board.AnswerWords();
            ReconstructionResult result = ReconstructionEvaluator.Evaluate(
                words, CurrentPuzzle.AcceptedSentences(), CurrentPuzzle.TrapWords);

            _board.PaintAnswer(result.PositionMatches);
            SetText(SimulationLabel, ReconstructionFeedbackText.BuildSimulationLine(words));

            if (result.IsCorrect)
            {
                Finish();
                SetText(VerdictLabel, ReconstructionFeedbackText.BuildVerdict(result, CurrentPuzzle.SuccessText, -1));
                ReconstructionSucceeded?.Invoke(CurrentPuzzle);
                return;
            }

            _failedChecks++;
            int attemptsLeft = CurrentPuzzle.MaxAttempts > 0 ? Math.Max(0, CurrentPuzzle.MaxAttempts - _failedChecks) : -1;
            SetText(VerdictLabel, ReconstructionFeedbackText.BuildVerdict(result, CurrentPuzzle.SuccessText, attemptsLeft));

            if (attemptsLeft == 0)
            {
                Finish();
                ReconstructionFailed?.Invoke(CurrentPuzzle);
                return;
            }

            _awaitingRetry = true;
        }

        /// <summary>After a miss: unlock the tiles where they are. After the end: reshuffle and restart.</summary>
        public void Retry()
        {
            if (CurrentPuzzle == null) return;

            if (_finished)
            {
                LoadPuzzle();
                return;
            }

            _awaitingRetry = false;
            _board.Unlock();
        }

        private void LoadPuzzle()
        {
            if (!_board.IsReady)
            {
                GD.PushError("[ReconstructionGameUI] Answer zone, word bank or tile scene is not assigned.");
                return;
            }

            _failedChecks = 0;
            _finished = false;
            _awaitingRetry = false;

            int seed = ShuffleSeed != 0 ? ShuffleSeed : System.Environment.TickCount;
            _board.Fill(ReconstructionBankBuilder.Build(
                CurrentPuzzle.TargetSentence, CurrentPuzzle.TrapWords, CurrentPuzzle.KeepFirstWordCase, seed));

            SetText(TitleLabel, CurrentPuzzle.Title);
            SetText(InstructionLabel, CurrentPuzzle.Instruction);
            SetText(SimulationLabel, ReconstructionFeedbackText.BuildSimulationLine(null));
            SetText(VerdictLabel, string.Empty);

            if (CurrentPuzzle.TimeLimitSeconds > 0f) _tracer.StartCountdown(CurrentPuzzle.TimeLimitSeconds);
            else _tracer.Stop();
        }

        private void HandleTimeExpired()
        {
            if (_finished) return;
            Finish();
            SetText(VerdictLabel, ReconstructionFeedbackText.BuildTimeoutVerdict());
            ReconstructionFailed?.Invoke(CurrentPuzzle);
        }

        private void Finish()
        {
            _finished = true;
            _awaitingRetry = false;
            _tracer.Stop();
        }

        private void SetPanelVisible(bool visible)
        {
            if (PanelRoot != null) PanelRoot.Visible = visible;
        }

        private static void SetText(Label label, string text)
        {
            if (label != null && IsInstanceValid(label)) label.Text = text;
        }
    }
}
