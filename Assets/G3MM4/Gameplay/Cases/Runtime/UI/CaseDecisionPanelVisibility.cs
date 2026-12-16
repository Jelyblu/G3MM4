using G3MM4.Gameplay.Cases.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Shows the assigned GameObject only when the case's current
    /// objective is <see cref="CaseObjectiveType.MakeDecision"/>. Hides
    /// it otherwise (including after the case completes). Subscribes to
    /// <see cref="CaseController.ObjectiveChanged"/> +
    /// <see cref="CaseController.CaseCompleted"/> so it never polls.
    /// </summary>
    [DisallowMultipleComponent]
    public class CaseDecisionPanelVisibility : MonoBehaviour
    {
        [SerializeField] private CaseController _caseController;
        [SerializeField] private GameObject _panel;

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

        private void HandleCaseStarted(CaseData _) => Render();
        private void HandleObjectiveChanged(CaseObjective _) => Render();
        private void HandleCaseCompleted(CaseData _) => Render();

        private void Render()
        {
            if (_panel == null) return;
            if (_caseController == null || !_caseController.State.IsStarted || _caseController.State.IsCompleted)
            {
                _panel.SetActive(false);
                return;
            }
            bool decision = _caseController.State.CurrentObjective.Type == CaseObjectiveType.MakeDecision;
            _panel.SetActive(decision);
        }
    }
}
