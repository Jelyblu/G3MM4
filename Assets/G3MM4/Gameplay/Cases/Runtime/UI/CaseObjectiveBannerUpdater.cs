using TMPro;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Screen-space banner label that mirrors the current
    /// <see cref="CaseObjective.Title"/> as the case advances. Subscribes
    /// to <see cref="CaseController.ObjectiveChanged"/> +
    /// <see cref="CaseController.CaseCompleted"/> so the text is always
    /// live without polling.
    /// </summary>
    [DisallowMultipleComponent]
    public class CaseObjectiveBannerUpdater : MonoBehaviour
    {
        [SerializeField] private CaseController _caseController;
        [SerializeField] private TextMeshProUGUI _label;

        [Tooltip("Text shown when the case has been marked completed.")]
        [SerializeField] private string _completedText = "Case closed. Return to the Lobby to record the outcome.";

        [Tooltip("Text shown while the case hasn't started yet.")]
        [SerializeField] private string _idleText = "Objective: — awaiting case start —";

        [Tooltip("How the current objective is shown; {0} is the objective title.")]
        [SerializeField] private string _objectiveFormat = "Objective: {0}";

        private void OnEnable()
        {
            ResolveController();
            if (_caseController == null) return;
            _caseController.CaseStarted += HandleCaseStarted;
            _caseController.ObjectiveChanged += HandleObjectiveChanged;
            _caseController.CaseCompleted += HandleCaseCompleted;
            Render();
        }

        private void OnDisable()
        {
            if (_caseController == null) return;
            _caseController.CaseStarted -= HandleCaseStarted;
            _caseController.ObjectiveChanged -= HandleObjectiveChanged;
            _caseController.CaseCompleted -= HandleCaseCompleted;
        }

        private void ResolveController()
        {
            if (_caseController == null)
                _caseController = FindFirstObjectByType<CaseController>(FindObjectsInactive.Include);
        }

        private void HandleCaseStarted(Data.CaseData _) => Render();
        private void HandleObjectiveChanged(Data.CaseObjective _) => Render();
        private void HandleCaseCompleted(Data.CaseData _) => Render();

        private void Render()
        {
            if (_label == null) return;
            if (_caseController == null || !_caseController.State.IsStarted)
            {
                _label.text = _idleText;
                return;
            }
            if (_caseController.State.IsCompleted)
            {
                _label.text = _completedText;
                return;
            }
            var current = _caseController.State.CurrentObjective;
            _label.text = string.Format(_objectiveFormat, current.Title);
        }
    }
}
