using System;
using System.Linq;
using G3MM4.Cases;
using G3MM4.Detective;
using G3MM4.Game.Cases;
using Godot;

namespace G3MM4.Game.Detective.UI
{
    /// <summary>Case and button wiring of the communicator, kept apart from its question flow.</summary>
    public partial class DetectiveCommunicatorUI
    {
        private void Bind(CaseController controller)
        {
            Unbind();
            _bound = controller;
            _bound.CaseStarted += HandleCaseStarted;
            _bound.ObjectiveChanged += HandleObjectiveChanged;
            // Unity bound once in Start. Re-entering the tree (a reparent) re-subscribes the
            // events but must not refill the hint budget or reopen the briefing.
            if (_initialized == controller) return;
            _initialized = controller;
            ResetBudget();
            if (_bound.State.IsStarted && !_bound.State.IsCompleted)
                HandleObjectiveChanged(_bound.State.CurrentObjective);
        }

        private void Unbind()
        {
            if (_bound == null) return;
            if (IsInstanceValid(_bound))
            {
                _bound.CaseStarted -= HandleCaseStarted;
                _bound.ObjectiveChanged -= HandleObjectiveChanged;
            }
            _bound = null;
        }

        private void HandleCaseStarted(CaseData _) => ResetBudget();

        private void HandleObjectiveChanged(CaseObjective objective)
        {
            if (AutoOpenOnBriefing && objective.Type == CaseObjectiveType.Briefing)
                OpenBriefing();
            else if (_briefingPending)
                SetBriefingPending(false); // the briefing was completed elsewhere (e.g. the debug panel)
        }

        private void ResetBudget()
        {
            _budget.Reset(Config != null ? Config.HintsPerCase : 3);
            RefreshHints();
        }

        private void Acknowledge()
        {
            SetBriefingPending(false);
            bool onBriefing = _bound != null && IsInstanceValid(_bound) && _bound.State.IsStarted
                              && !_bound.State.IsCompleted
                              && _bound.State.CurrentObjective.Type == CaseObjectiveType.Briefing;
            if (CompleteBriefingOnAcknowledge && onBriefing) _bound.CompleteCurrentObjective();
            Close();
        }

        private void SubmitTyped()
        {
            if (Input == null) return;
            string text = Input.Text;
            Input.Text = string.Empty;
            Ask(DetectiveQuestionKind.Free, text);
        }

        private DetectiveQuickQuestion[] QuickQuestions() => Config != null
            ? ((IDetectiveCommunicatorConfig)Config).QuickQuestions.ToArray()
            : new DetectiveQuickQuestion[0];

        private void WireButtons()
        {
            if (OpenButton != null) OpenButton.Pressed += Open;
            if (CloseButton != null) CloseButton.Pressed += Close;
            if (SendButton != null) SendButton.Pressed += SubmitTyped;
            if (AcknowledgeButton != null) AcknowledgeButton.Pressed += Acknowledge;
            if (Input != null) Input.TextSubmitted += HandleSubmitted;

            // Cached so _ExitTree can unsubscribe the same delegates (a fresh lambda would be a no-op).
            var questions = QuickQuestions();
            _quickHandlers.Clear();
            for (int i = 0; i < QuickButtons.Count && i < questions.Length; i++)
            {
                var button = QuickButtons[i];
                if (button == null) continue;
                var quick = questions[i];
                Action handler = () => Ask(quick.Kind, quick.Question);
                button.Pressed += handler;
                _quickHandlers.Add((button, handler));
            }
        }

        private void UnwireButtons()
        {
            if (OpenButton != null && IsInstanceValid(OpenButton)) OpenButton.Pressed -= Open;
            if (CloseButton != null && IsInstanceValid(CloseButton)) CloseButton.Pressed -= Close;
            if (SendButton != null && IsInstanceValid(SendButton)) SendButton.Pressed -= SubmitTyped;
            if (AcknowledgeButton != null && IsInstanceValid(AcknowledgeButton)) AcknowledgeButton.Pressed -= Acknowledge;
            if (Input != null && IsInstanceValid(Input)) Input.TextSubmitted -= HandleSubmitted;
            foreach (var (button, handler) in _quickHandlers)
                if (IsInstanceValid(button)) button.Pressed -= handler;
            _quickHandlers.Clear();
        }

        private void ApplyQuickQuestionLabels()
        {
            var questions = QuickQuestions();
            for (int i = 0; i < QuickButtons.Count; i++)
            {
                var button = QuickButtons[i];
                if (button == null) continue;
                bool used = i < questions.Length;
                button.Visible = used;
                var label = button.GetNodeOrNull<Label>("Label");
                if (used && label != null) label.Text = questions[i].Label;
            }
        }

        private void HandleSubmitted(string _) => SubmitTyped();
    }
}
