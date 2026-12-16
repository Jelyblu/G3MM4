using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Button that becomes available after the Aegis-7 interrogation ends
    /// and takes the player to the Room 404 scene. Availability logic is
    /// delegated to <see cref="Room404UnlockGate"/>; this class keeps only
    /// the UI wiring and scene-load side-effect.
    /// </summary>
    [DisallowMultipleComponent]
    public class Room404EntranceButton : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CaseController _caseController;
        [SerializeField] private InterrogationGameUI _interrogationUI;
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _buttonRoot;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("Gate")]
        [SerializeField] private string _requiredNpcId = "aegis_7";
        [SerializeField] private bool _requireInterrogationExit = true;
        [SerializeField] private bool _hideUntilAvailable = true;

        [Header("Scene")]
        [SerializeField] private string _targetSceneName = "Case01Room404";
        [SerializeField] private string _targetScenePath = "Assets/Gemma/Scenes/Test/Case01Room404.unity";
        [SerializeField] private string _buttonText = "Enter Room 404";

        private Room404UnlockGate _gate;
        private bool _interrogationSucceededThisSession;
        private bool _interrogationClosedAfterSuccess;

        private void Awake()
        {
            _gate = new Room404UnlockGate(_requiredNpcId);
            ResolveReferences();
            ApplyLabel();
            RefreshAvailability();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (_button != null) _button.onClick.AddListener(LoadRoom404);
            SubscribeToInterrogation();
            RefreshAvailability();
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(LoadRoom404);
            UnsubscribeFromInterrogation();
        }

        private void Update()
        {
            if (Time.frameCount % 15 != 0) return;
            ResolveReferences();
            RefreshAvailability();
        }

        // ── Setup ────────────────────────────────────────────────────────

        private void ResolveReferences()
        {
            if (_button == null) _button = GetComponentInChildren<Button>(true);
            if (_buttonRoot == null) _buttonRoot = _button != null ? _button.gameObject : gameObject;
            if (_label == null && _buttonRoot != null)
                _label = _buttonRoot.GetComponentInChildren<TextMeshProUGUI>(true);
            if (_caseController == null) _caseController = CaseController.Active;
            if (_interrogationUI == null)
                _interrogationUI = FindFirstObjectByType<InterrogationGameUI>(FindObjectsInactive.Include);

            ApplyLabel();
        }

        private void SubscribeToInterrogation()
        {
            if (_interrogationUI == null) return;
            _interrogationUI.InterrogationSucceeded -= HandleInterrogationSucceeded;
            _interrogationUI.InterrogationClosed -= HandleInterrogationClosed;
            _interrogationUI.InterrogationSucceeded += HandleInterrogationSucceeded;
            _interrogationUI.InterrogationClosed += HandleInterrogationClosed;
        }

        private void UnsubscribeFromInterrogation()
        {
            if (_interrogationUI == null) return;
            _interrogationUI.InterrogationSucceeded -= HandleInterrogationSucceeded;
            _interrogationUI.InterrogationClosed -= HandleInterrogationClosed;
        }

        // ── Event handlers ───────────────────────────────────────────────

        private void HandleInterrogationSucceeded(NPCProfile npc)
        {
            if (!_gate.MatchesRequiredNpc(npc)) return;
            _interrogationSucceededThisSession = true;
            RefreshAvailability();
        }

        private void HandleInterrogationClosed(NPCProfile npc, bool succeeded)
        {
            if (!succeeded || !_gate.MatchesRequiredNpc(npc)) return;
            _interrogationClosedAfterSuccess = true;
            RefreshAvailability();
        }

        // ── Availability ─────────────────────────────────────────────────

        private void RefreshAvailability()
        {
            bool unlocked = _gate.IsUnlocked(_caseController, _interrogationSucceededThisSession);
            bool exited = !_requireInterrogationExit
                       || _interrogationClosedAfterSuccess
                       || _interrogationUI == null
                       || !_interrogationUI.IsInterrogationVisible;
            bool available = unlocked && exited;

            if (_buttonRoot != null && _hideUntilAvailable)
                _buttonRoot.SetActive(available);
            if (_button != null) _button.interactable = available;
        }

        // ── Scene load ───────────────────────────────────────────────────

        private void LoadRoom404()
        {
            ResolveReferences();

            if (!_gate.IsUnlocked(_caseController, _interrogationSucceededThisSession))
            {
                Debug.LogWarning("[Room404EntranceButton] Room 404 is still locked.", this);
                RefreshAvailability();
                return;
            }

            EnsureRoomObjectiveIsActive();

#if UNITY_EDITOR
            if (Application.isPlaying && !string.IsNullOrWhiteSpace(_targetScenePath))
            {
                EditorSceneManager.LoadSceneInPlayMode(
                    _targetScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            if (!string.IsNullOrWhiteSpace(_targetSceneName))
                SceneManager.LoadScene(_targetSceneName);
        }

        private void EnsureRoomObjectiveIsActive()
        {
            if (_caseController == null || !_caseController.State.IsStarted || _caseController.State.IsCompleted)
                return;
            if (_caseController.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc)
                _caseController.CompleteCurrentObjective();
        }

        private void ApplyLabel()
        {
            if (_label != null) _label.text = _buttonText;
        }
    }
}
