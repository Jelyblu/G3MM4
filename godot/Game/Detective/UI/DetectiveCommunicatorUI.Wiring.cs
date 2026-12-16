using System;
using System.Linq;
using G3MM4.Cases;
using G3MM4.Detective;
using Godot;

namespace G3MM4.Game.Detective.UI
{
    /// <summary>Button and input wiring of the communicator, kept apart from its question flow.</summary>
    public partial class DetectiveCommunicatorUI
    {
        private void Acknowledge()
        {
            SetAcknowledgeVisible(false);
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
