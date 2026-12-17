using System;
using System.Collections.Generic;
using System.Linq;
using G3MM4.Cases;
using G3MM4.Detective;
using G3MM4.Game.Cases;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Detective.UI
{
    /// <summary>
    /// The communicator: G3MM4's only line to Marius (GDD §2). Opens the
    /// case briefing for free, then answers a limited number of questions
    /// per case. Questions are only charged when a request really starts,
    /// so an offline model or a busy engine never costs the player a hint.
    /// Lives on the communicator's CanvasLayer (res://Scenes/UI/DetectiveCommunicatorUI.tscn).
    /// </summary>
    [GlobalClass]
    public partial class DetectiveCommunicatorUI : CanvasLayer
    {
        [ExportGroup("References")]
        [Export] public CaseController CaseController { get; set; }
        [Export] public InferenceEngineBase InferenceEngine { get; set; }
        [Export] public DetectiveCommunicatorConfig Config { get; set; }

        [ExportGroup("View")]
        [Export] public Control Window { get; set; }
        [Export] public BaseButton OpenButton { get; set; }
        [Export] public BaseButton CloseButton { get; set; }
        [Export] public Label QuestionLabel { get; set; }
        [Export] public Label AnswerLabel { get; set; }
        [Export] public Label HintsLabel { get; set; }
        [Export] public LineEdit Input { get; set; }
        [Export] public BaseButton SendButton { get; set; }
        [Export] public BaseButton AcknowledgeButton { get; set; }
        /// <summary>
        /// Full-screen catcher behind the window, shown while the briefing waits for ENTENDIDO,
        /// so the scene cannot be clicked before the player has heard the case (a deliberate change
        /// from Unity, where an inspection card could open over the unread briefing).
        /// </summary>
        [Export] public Control BriefingBlocker { get; set; }
        [Export] public Godot.Collections.Array<BaseButton> QuickButtons { get; set; } = new();

        [ExportGroup("Briefing")]
        [Export] public bool AutoOpenOnBriefing { get; set; } = true;
        [Export] public bool CompleteBriefingOnAcknowledge { get; set; } = true;

        [ExportGroup("Audio")]
        [Export] public AudioStreamPlayer TypingAudioSource { get; set; }
        [Export] public Vector2 TypingPitchRange { get; set; } = new Vector2(0.94f, 1.06f);

        private DetectiveHintBudget _budget;
        private DetectiveNarratorRequest _narrator;
        private TypingAudioLoop _typingAudio;
        private CaseController _bound;
        private CaseController _initialized;
        private readonly List<(BaseButton, Action)> _quickHandlers = new();
        private bool _briefingPending;

        public int HintsRemaining => _budget != null ? _budget.Remaining : 0;

        private IInferenceEngine Engine => InferenceEngineBase.Find(this, InferenceEngine);

        public override void _Ready()
        {
            _budget = new DetectiveHintBudget(Config != null ? Config.HintsPerCase : 3);
            _typingAudio = new TypingAudioLoop(TypingAudioSource, TypingPitchRange);
            _narrator = new DetectiveNarratorRequest(AnswerLabel, _typingAudio);
            ApplyQuickQuestionLabels();
            SetWindowVisible(false);
            RefreshHints();
        }

        public override void _EnterTree()
        {
            WireButtons();
            CallDeferred(MethodName.BindWhenCaseExists);
        }

        public override void _ExitTree()
        {
            UnwireButtons();
            Unbind();
            _narrator?.Cancel();
        }

        // Unity's Start coroutine: the case controller may live in a scene that finishes loading after us.
        private async void BindWhenCaseExists()
        {
            if (!IsInsideTree() || _budget == null) return;
            while (CaseController == null || !IsInstanceValid(CaseController))
            {
                CaseController = CaseController.Active;
                if (CaseController != null) break;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
            }
            Bind(CaseController);
        }

        public void Open() => SetWindowVisible(true);

        public void Close() { _narrator?.Cancel(); SetWindowVisible(false); }

        /// <summary>Free summary of the case. Falls back to the case's Spanish briefing when the model is offline.</summary>
        public void OpenBriefing()
        {
            SetWindowVisible(true);
            SetBriefingPending(true);
            SetQuestion("Informe del caso");

            var ctx = Collect(DetectiveQuestionKind.Free, "", HintsRemaining);
            if (!EngineReady())
            {
                string local = OfflineBriefing();
                SetAnswer(local.Length > 0 ? local : OfflineLine());
                return;
            }
            _narrator.RequestStreaming(Engine, DetectivePromptBuilder.BuildBriefing(ctx));
        }

        public void Ask(DetectiveQuestionKind kind, string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return;
            SetWindowVisible(true);

            // Busy: leave the streaming answer alone and say so in the counter line.
            var engine = Engine;
            if (engine != null && engine.IsGenerating)
            {
                if (HintsLabel != null && Config != null) HintsLabel.Text = Config.BusyLine;
                return;
            }

            // A question asked during the briefing must not take away the only way out of it.
            SetAcknowledgeVisible(_briefingPending);
            SetQuestion(question.Trim());
            if (!EngineReady()) { SetAnswer(OfflineLine()); return; }
            if (!_budget.TryConsume()) { SetAnswer(Config != null ? Config.OutOfHintsLine : ""); RefreshHints(); return; }

            RefreshHints();
            var ctx = Collect(kind, question, _budget.Remaining);
            _narrator.RequestStreaming(engine, DetectivePromptBuilder.BuildQuestion(ctx));
        }

        private DetectivePromptContext Collect(DetectiveQuestionKind kind, string question, int hintsLeft)
        {
            bool hasCase = CaseController != null && IsInstanceValid(CaseController);
            return DetectiveContextCollector.Collect(
                hasCase ? CaseController.CaseData : null,
                hasCase ? CaseController.State : null,
                hasCase ? CaseController.Inventory : null,
                Config, kind, question, hintsLeft);
        }

        private bool EngineReady()
        {
            var engine = Engine;
            return engine != null && engine.State == ModelLoadState.Ready && !engine.IsGenerating;
        }

        private string OfflineBriefing()
        {
            var caseData = CaseController != null && IsInstanceValid(CaseController) ? CaseController.CaseData : null;
            return caseData != null ? caseData.BriefingForCommunicator.Trim() : string.Empty;
        }

        private string OfflineLine() => Config != null ? Config.OfflineLine : "";

        private void RefreshHints()
        {
            if (HintsLabel != null && _budget != null)
                HintsLabel.Text = $"Consultas: {_budget.Remaining}/{_budget.Capacity}";
        }

        private void SetWindowVisible(bool visible) { if (Window != null) Window.Visible = visible; }

        private void SetAcknowledgeVisible(bool visible)
        {
            if (AcknowledgeButton != null) AcknowledgeButton.Visible = visible;
        }

        private void SetBriefingPending(bool pending)
        {
            _briefingPending = pending;
            SetAcknowledgeVisible(pending);
            if (BriefingBlocker != null) BriefingBlocker.Visible = pending;
            // While the briefing blocks the scene, ENTENDIDO is the only way to close the window.
            if (CloseButton != null) CloseButton.Visible = !pending;
        }

        private void SetQuestion(string text) { if (QuestionLabel != null) QuestionLabel.Text = text; }

        private void SetAnswer(string text)
        {
            _narrator?.Cancel();
            if (AnswerLabel != null) AnswerLabel.Text = text;
        }
    }
}
