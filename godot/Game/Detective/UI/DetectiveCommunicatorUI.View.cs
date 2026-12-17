namespace G3MM4.Game.Detective.UI
{
    /// <summary>The communicator's view setters, kept apart from its question flow.</summary>
    public partial class DetectiveCommunicatorUI
    {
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
