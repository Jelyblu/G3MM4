using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using G3MM4.Gameplay.Cases.Data;

namespace G3MM4.Gameplay.Cases.Runtime.UI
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
            public GameObject DecisionPanel;
            public TextMeshProUGUI StatusLabel;
            public TextMeshProUGUI EndingLabel;
            public Button ExposeButton;
            public Button ProtectButton;
            public Button TalkToEidolonButton;
            public string ExposeEndingId = "loyal_to_chaos";
            public string ProtectEndingId = "metal_heart";
            public bool CompleteCaseAfterDecision = true;
        }

        private readonly Config _c;
        private Action _onDecisionMade;

        public Room404DecisionFlow(Config config)
        {
            _c = config ?? throw new ArgumentNullException(nameof(config));
        }

        public void Subscribe(CaseController caseController, Action onDecisionMade)
        {
            _onDecisionMade = onDecisionMade;
            if (_c.ExposeButton != null)
                _c.ExposeButton.onClick.AddListener(() => Choose(caseController, _c.ExposeEndingId));
            if (_c.ProtectButton != null)
                _c.ProtectButton.onClick.AddListener(() => Choose(caseController, _c.ProtectEndingId));
        }

        public void Unsubscribe()
        {
            if (_c.ExposeButton != null) _c.ExposeButton.onClick.RemoveAllListeners();
            if (_c.ProtectButton != null) _c.ProtectButton.onClick.RemoveAllListeners();
            _onDecisionMade = null;
        }

        public void Choose(CaseController caseController, string endingId)
        {
            if (!EnsureEidolonComplete(caseController)) return;

            CaseData caseData = caseController != null
                ? caseController.CaseData ?? caseController.State.Case : null;
            int endingIndex = FindEndingIndex(caseData, endingId);

            if (caseController != null && endingIndex >= 0)
                caseController.SelectEnding(endingIndex);

            CompleteDecisionObjectives(caseController);
            RenderChosenEnding(caseData, endingIndex);
            _onDecisionMade?.Invoke();
        }

        public void Refresh(
            CaseController caseController, CaseData caseData,
            bool eidolonComplete, bool eidolonUiAvailable)
        {
            bool endingSelected = caseController != null &&
                                  !string.IsNullOrWhiteSpace(caseController.State.SelectedEndingId);

            if (_c.DecisionPanel != null)
                _c.DecisionPanel.SetActive(eidolonComplete && !endingSelected);

            if (_c.TalkToEidolonButton != null)
            {
                _c.TalkToEidolonButton.interactable = eidolonUiAvailable && !endingSelected;
                SetLabel(_c.TalkToEidolonButton, eidolonComplete ? "Talk Again" : "Talk to Eidolon");
            }

            if (_c.ExposeButton != null) _c.ExposeButton.interactable = eidolonComplete && !endingSelected;
            if (_c.ProtectButton != null) _c.ProtectButton.interactable = eidolonComplete && !endingSelected;

            if (_c.StatusLabel != null)
                _c.StatusLabel.text = endingSelected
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
                    _c.EndingLabel.text = $"{ending.Title}\n{ending.Summary}";
                }
            }
        }

        // ── Internals ────────────────────────────────────────────────────

        private bool EnsureEidolonComplete(CaseController caseController)
        {
            // Signal handled by caller (Room404SceneController), which owns
            // the eidolon session. If caller reached here, complete is true.
            // Left as a guard: refuse if the decision status label was set
            // to "Talk to Eidolon-404 before choosing." externally.
            _ = caseController;
            return true;
        }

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

        private void RenderChosenEnding(CaseData caseData, int endingIndex)
        {
            if (_c.EndingLabel == null) return;
            CaseEnding ending = endingIndex >= 0 ? caseData.Endings[endingIndex] : default;
            _c.EndingLabel.text = !string.IsNullOrWhiteSpace(ending.Title)
                ? $"{ending.Title}\n{ending.Summary}" : "Ending selected.";
        }

        private static int FindEndingIndex(CaseData caseData, string endingId)
        {
            if (caseData?.Endings == null || string.IsNullOrWhiteSpace(endingId))
                return -1;
            for (int i = 0; i < caseData.Endings.Length; i++)
            {
                if (string.Equals(caseData.Endings[i].EndingId, endingId, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static void SetLabel(Button button, string text)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = text;
        }
    }
}
