using System;
using G3MM4.Cases;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Drives the "expose vs protect" decision panel in Room 404: enables
    /// the buttons when Eidolon has been heard, wires the button clicks to
    /// <see cref="CaseController.SelectEnding"/>, marks the MakeDecision
    /// (and optional Report) objectives complete, and renders the resulting
    /// ending title/summary. Plain class — owned by
    /// <see cref="Room404SceneController"/>.
    /// </summary>
    public sealed class Room404DecisionFlow
    {
        public sealed class Config
        {
            public CanvasItem DecisionPanel;
            public Label StatusLabel;
            public Label EndingLabel;
            public BaseButton ExposeButton;
            public BaseButton ProtectButton;
            public BaseButton TalkToEidolonButton;
            public string ExposeEndingId = "loyal_to_chaos";
            public string ProtectEndingId = "metal_heart";
            public bool CompleteCaseAfterDecision = true;
        }

        private readonly Config _c;

        public Room404DecisionFlow(Config config)
        {
            _c = config ?? throw new ArgumentNullException(nameof(config));
        }

        public void Choose(CaseController caseController, string endingId)
        {
            ICaseData caseData = caseController != null
                ? (ICaseData)caseController.CaseData ?? caseController.State.Case : null;
            int endingIndex = FindEndingIndex(caseData, endingId);

            if (caseController != null && endingIndex >= 0)
                caseController.SelectEnding(endingIndex);

            CompleteDecisionObjectives(caseController);
            RenderChosenEnding(caseData, endingIndex);
        }

        public void Refresh(
            CaseController caseController, ICaseData caseData,
            bool eidolonComplete, bool eidolonUiAvailable)
        {
            bool endingSelected = caseController != null &&
                                  !string.IsNullOrWhiteSpace(caseController.State.SelectedEndingId);

            if (_c.DecisionPanel != null)
                _c.DecisionPanel.Visible = eidolonComplete && !endingSelected;

            if (_c.TalkToEidolonButton != null)
            {
                _c.TalkToEidolonButton.Disabled = !(eidolonUiAvailable && !endingSelected);
                SetLabel(_c.TalkToEidolonButton, eidolonComplete ? "Talk Again" : "Talk to Eidolon");
            }

            if (_c.ExposeButton != null) _c.ExposeButton.Disabled = !(eidolonComplete && !endingSelected);
            if (_c.ProtectButton != null) _c.ProtectButton.Disabled = !(eidolonComplete && !endingSelected);

            if (_c.StatusLabel != null)
                _c.StatusLabel.Text = endingSelected
                    ? "Case closed."
                    : eidolonComplete
                        ? "Eidolon has spoken. Choose Vesper's fate."
                        : "Decision locked. Talk to Eidolon-404 first.";

            if (_c.EndingLabel != null && endingSelected && caseData != null)
            {
                int idx = FindEndingIndex(caseData, caseController.State.SelectedEndingId);
                if (idx >= 0)
                {
                    CaseEnding ending = caseData.Endings[idx];
                    _c.EndingLabel.Text = $"{ending.Title}\n{ending.Summary}";
                }
            }
        }

        // ── Internals ────────────────────────────────────────────────────

        private void CompleteDecisionObjectives(CaseController caseController)
        {
            if (caseController == null || !caseController.State.IsStarted || caseController.State.IsCompleted)
                return;
            if (caseController.State.CurrentObjective.Type == CaseObjectiveType.MakeDecision)
                caseController.CompleteCurrentObjective();

            if (_c.CompleteCaseAfterDecision &&
                !caseController.State.IsCompleted &&
                caseController.State.CurrentObjective.Type == CaseObjectiveType.Report)
                caseController.CompleteCurrentObjective();
        }

        private void RenderChosenEnding(ICaseData caseData, int endingIndex)
        {
            if (_c.EndingLabel == null) return;
            CaseEnding ending = endingIndex >= 0 ? caseData.Endings[endingIndex] : default;
            _c.EndingLabel.Text = !string.IsNullOrWhiteSpace(ending.Title)
                ? $"{ending.Title}\n{ending.Summary}" : "Ending selected.";
        }

        private static int FindEndingIndex(ICaseData caseData, string endingId)
        {
            if (caseData?.Endings == null || string.IsNullOrWhiteSpace(endingId))
                return -1;
            for (int i = 0; i < caseData.Endings.Count; i++)
            {
                if (string.Equals(caseData.Endings[i].EndingId, endingId, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static void SetLabel(Node button, string text)
        {
            if (button == null) return;
            var label = button.GetNodeOrNull<Label>("Label");
            if (label != null) label.Text = text;
            else if (button is Button plain) plain.Text = text;
        }
    }
}
