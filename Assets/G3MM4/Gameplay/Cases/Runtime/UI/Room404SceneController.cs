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
    /// Coordinates the Room 404 scene: renders objective/truth/context
    /// labels, orchestrates the Eidolon-404 companion conversation, and
    /// exposes the final expose/protect decision. Delegates text rendering
    /// to <see cref="Room404TextBuilder"/>, the decision panel to
    /// <see cref="Room404DecisionFlow"/>, and the Eidolon session lifecycle
    /// to <see cref="Room404EidolonSession"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class Room404SceneController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CaseController _caseController;
        [SerializeField] private GameObject _solutionPanel;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _objectiveLabel;
        [SerializeField] private TextMeshProUGUI _truthLabel;
        [SerializeField] private TextMeshProUGUI _contextLabel;
        [SerializeField] private Button _returnButton;

        [Header("Eidolon Interrogation")]
        [SerializeField] private NPCProfile _eidolonProfile;
        [SerializeField] private InterrogationGameUI _eidolonInterrogationUI;
        [SerializeField] private Button _talkToEidolonButton;

        [Header("Decision")]
        [SerializeField] private GameObject _decisionPanel;
        [SerializeField] private TextMeshProUGUI _decisionStatusLabel;
        [SerializeField] private TextMeshProUGUI _endingLabel;
        [SerializeField] private Button _exposeButton;
        [SerializeField] private Button _protectButton;
        [SerializeField] private string _exposeEndingId = "loyal_to_chaos";
        [SerializeField] private string _protectEndingId = "metal_heart";
        [SerializeField] private bool _completeCaseAfterDecision = true;

        [Header("Scene")]
        [SerializeField] private string _returnSceneName = "Case01Test";
        [SerializeField] private string _returnScenePath = "Assets/Gemma/Scenes/Test/Case01Test.unity";

        private Room404EidolonSession _eidolonSession;
        private Room404DecisionFlow _decisionFlow;

        private void Awake()
        {
            EnsureHelpers();
            ResolveReferences();
            Refresh();
        }

        private void OnEnable()
        {
            EnsureHelpers();
            ResolveReferences();

            if (_returnButton != null) _returnButton.onClick.AddListener(ReturnToInvestigation);
            if (_talkToEidolonButton != null) _talkToEidolonButton.onClick.AddListener(BeginEidolonConversation);
            if (_exposeButton != null) _exposeButton.onClick.AddListener(() => AttemptChoose(_exposeEndingId));
            if (_protectButton != null) _protectButton.onClick.AddListener(() => AttemptChoose(_protectEndingId));

            _eidolonSession.Subscribe(_caseController);
            _eidolonSession.ConversationCompleted += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_returnButton != null) _returnButton.onClick.RemoveListener(ReturnToInvestigation);
            if (_talkToEidolonButton != null) _talkToEidolonButton.onClick.RemoveListener(BeginEidolonConversation);
            if (_exposeButton != null) _exposeButton.onClick.RemoveAllListeners();
            if (_protectButton != null) _protectButton.onClick.RemoveAllListeners();

            if (_eidolonSession != null)
            {
                _eidolonSession.Unsubscribe();
                _eidolonSession.ConversationCompleted -= Refresh;
            }
        }

        // ── Coordination ─────────────────────────────────────────────────

        public void Refresh()
        {
            ResolveReferences();

            CaseData caseData = _caseController != null
                ? _caseController.CaseData ?? _caseController.State.Case : null;
            bool eidolonComplete = _eidolonSession.IsComplete(_caseController);

            if (_titleLabel != null)     _titleLabel.text = "Room 404";
            if (_objectiveLabel != null) _objectiveLabel.text = Room404TextBuilder.BuildObjective(_caseController, eidolonComplete);
            if (_truthLabel != null)     _truthLabel.text = Room404TextBuilder.BuildTruth(caseData, eidolonComplete);
            if (_contextLabel != null)   _contextLabel.text = Room404TextBuilder.BuildContext(_caseController, caseData, eidolonComplete);

            _decisionFlow.Refresh(_caseController, caseData, eidolonComplete, _eidolonSession.UI != null);
        }

        // ── Actions ──────────────────────────────────────────────────────

        private void BeginEidolonConversation()
        {
            ResolveReferences();
            if (!_eidolonSession.BeginConversation(_caseController))
            {
                if (_eidolonSession.Profile == null)
                    Debug.LogWarning("[Room404SceneController] Eidolon NPCProfile is not assigned.", this);
                if (_eidolonSession.UI == null)
                    Debug.LogWarning("[Room404SceneController] Eidolon interrogation UI is not assigned.", this);
                return;
            }
            Refresh();
        }

        private void AttemptChoose(string endingId)
        {
            if (!_eidolonSession.IsComplete(_caseController))
            {
                if (_decisionStatusLabel != null)
                    _decisionStatusLabel.text = "Talk to Eidolon-404 before choosing.";
                return;
            }
            _decisionFlow.Choose(_caseController, endingId);
        }

        private void ReturnToInvestigation()
        {
#if UNITY_EDITOR
            if (Application.isPlaying && !string.IsNullOrWhiteSpace(_returnScenePath))
            {
                EditorSceneManager.LoadSceneInPlayMode(
                    _returnScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            if (Application.isPlaying && !string.IsNullOrWhiteSpace(_returnSceneName))
            {
                SceneManager.LoadScene(_returnSceneName);
                return;
            }
            if (_solutionPanel != null) _solutionPanel.SetActive(false);
        }

        // ── Setup ────────────────────────────────────────────────────────

        private void EnsureHelpers()
        {
            _eidolonSession ??= new Room404EidolonSession();
            _decisionFlow ??= new Room404DecisionFlow(new Room404DecisionFlow.Config
            {
                DecisionPanel = _decisionPanel,
                StatusLabel = _decisionStatusLabel,
                EndingLabel = _endingLabel,
                ExposeButton = _exposeButton,
                ProtectButton = _protectButton,
                TalkToEidolonButton = _talkToEidolonButton,
                ExposeEndingId = _exposeEndingId,
                ProtectEndingId = _protectEndingId,
                CompleteCaseAfterDecision = _completeCaseAfterDecision
            });
        }

        private void ResolveReferences()
        {
            if (_caseController == null) _caseController = CaseController.Active;
            _eidolonSession.Resolve(_eidolonProfile, _eidolonInterrogationUI, _caseController);
        }
    }
}
