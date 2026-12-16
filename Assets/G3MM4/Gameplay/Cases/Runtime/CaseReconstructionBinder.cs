using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Reconstruction.Data;
using G3MM4.Gameplay.Reconstruction.Runtime.UI;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    /// <summary>
    /// Connects the case flow to the simulation panel: when the current
    /// objective is ReconstructScene it opens that objective's puzzle, and a
    /// correct reconstruction completes the objective.
    /// </summary>
    public class CaseReconstructionBinder : MonoBehaviour
    {
        [SerializeField] private CaseController _caseController;
        [SerializeField] private ReconstructionGameUI _reconstructionUI;

        [Tooltip("Open the panel by itself when a ReconstructScene objective becomes current. Turn off to open it from a world object instead.")]
        [SerializeField] private bool _openOnObjective = true;
        [SerializeField] private bool _advanceObjectiveOnSuccess = true;
        [Tooltip("The panel waits to open while any of these is active, so it never covers an interrogation mid-sentence.")]
        [SerializeField] private GameObject[] _waitWhileActive;

        [Tooltip("Shown only while the objective is ReconstructScene and the panel is closed, so a closed or failed simulation can be reopened.")]
        [SerializeField] private GameObject _reopenButton;

        private bool _openPending;

        private void Awake()
        {
            if (_caseController == null)
                _caseController = FindFirstObjectByType<CaseController>();
            if (_reconstructionUI == null)
                _reconstructionUI = FindFirstObjectByType<ReconstructionGameUI>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (_caseController != null)
                _caseController.ObjectiveChanged += HandleObjectiveChanged;
            if (_reconstructionUI != null)
                _reconstructionUI.ReconstructionSucceeded += HandleSuccess;
        }

        private void OnDisable()
        {
            if (_caseController != null)
                _caseController.ObjectiveChanged -= HandleObjectiveChanged;
            if (_reconstructionUI != null)
                _reconstructionUI.ReconstructionSucceeded -= HandleSuccess;
        }

        private void Start()
        {
            // The case may have reached the objective before this binder subscribed.
            if (_caseController != null && _caseController.State.IsStarted && !_caseController.State.IsCompleted)
                HandleObjectiveChanged(_caseController.State.CurrentObjective);
        }

        private void Update()
        {
            if (_reopenButton != null)
                _reopenButton.SetActive(IsReconstructionCurrent() && _reconstructionUI != null && !_reconstructionUI.IsOpen);

            if (!_openPending || AnyBlockerActive()) return;
            _openPending = false;
            OpenCurrentPuzzle();
        }

        private bool IsReconstructionCurrent() =>
            _caseController != null && _caseController.State.IsStarted && !_caseController.State.IsCompleted &&
            _caseController.State.CurrentObjective.Type == CaseObjectiveType.ReconstructScene;

        /// <summary>Opens the current objective's puzzle. Wire this to a world button or object when _openOnObjective is off.</summary>
        public void OpenCurrentPuzzle()
        {
            if (_reconstructionUI == null || !IsReconstructionCurrent()) return;

            CaseObjective objective = _caseController.State.CurrentObjective;

            if (objective.ReconstructionPuzzle == null)
            {
                Debug.LogWarning($"[CaseReconstructionBinder] Objective '{objective.ObjectiveId}' has no ReconstructionPuzzle assigned.");
                return;
            }
            _reconstructionUI.Open(objective.ReconstructionPuzzle);
        }

        private void HandleObjectiveChanged(CaseObjective objective)
        {
            _openPending = _openOnObjective && objective.Type == CaseObjectiveType.ReconstructScene;
        }

        private bool AnyBlockerActive()
        {
            if (_waitWhileActive == null) return false;
            foreach (var blocker in _waitWhileActive)
                if (blocker != null && blocker.activeInHierarchy) return true;
            return false;
        }

        private void HandleSuccess(ReconstructionPuzzle puzzle)
        {
            if (!_advanceObjectiveOnSuccess || _caseController == null) return;
            if (!_caseController.State.IsStarted || _caseController.State.IsCompleted) return;

            CaseObjective objective = _caseController.State.CurrentObjective;
            if (objective.Type == CaseObjectiveType.ReconstructScene && objective.ReconstructionPuzzle == puzzle)
                _caseController.CompleteCurrentObjective();
        }
    }
}
