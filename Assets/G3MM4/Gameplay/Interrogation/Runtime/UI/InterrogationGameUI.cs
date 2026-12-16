using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Shards.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// Main controller for the interrogation minigame UI. Coordinates the
    /// send loop, session state, and result signaling. Prompt building,
    /// chat rendering, cooperation display, session reset, and status
    /// presentation are delegated to focused helpers under
    /// <c>Interrogation/Runtime/</c>.
    /// </summary>
    [RequireComponent(typeof(InferenceEngineBase))]
    public class InterrogationGameUI : MonoBehaviour
    {
        [Header("NPC Settings")]
        [Tooltip("Optional data asset. When assigned, it overrides the legacy name and prompt fields below.")]
        [SerializeField] private NPCProfile _npcProfile;
        [SerializeField] private string _npcName = "Kaito";

        [Tooltip("Optional case controller used to inject case facts and discovered clues into the prompt.")]
        [SerializeField] private CaseController _caseController;

        [Tooltip("Allow the NPC to reveal the full case truth after cooperation reaches 100%.")]
        [SerializeField] private bool _revealCaseTruthAtMaxCooperation = true;

        [Tooltip("Allow this encounter to be closed after the NPC has answered at least once, even without max cooperation.")]
        [SerializeField] private bool _allowExitAfterFirstResponse;

        [Tooltip("Clear the model's conversation/session state whenever a new interrogation encounter starts.")]
        [SerializeField] private bool _resetModelSessionOnNewEncounter = true;

        [TextArea(3, 10)]
        [SerializeField] private string _systemPrompt =
            "You are {NPC}, a hostile cyberpunk informant in a neon-lit bar. " +
            "You distrust corporate agents. The player is trying to extract " +
            "information about Server Zeta. Always respond in English, in character. " +
            "Score tension_level negatively when the player is rude OR when their " +
            "English grammar is clearly wrong; positively when they are respectful " +
            "and grammatically correct. " +
            "If the player's English has a clear grammar mistake, give a very short " +
            "correction in grammar_feedback (in English, one sentence). " +
            "If grammar is fine, leave grammar_feedback as an empty string.";

        [Header("Help Tokens")]
        [SerializeField] private List<HelpToken> _availableTokens = new List<HelpToken>();

        [Header("UI References")]
        [SerializeField] private GameObject _uiRoot;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _npcNameLabel;
        [SerializeField] private TextMeshProUGUI _statusLabel;
        [SerializeField] private Slider _cooperationBar;
        [SerializeField] private Image _cooperationFill;
        [SerializeField] private TextMeshProUGUI _cooperationLabel;
        [SerializeField] private ScrollRect _chatScroll;
        [SerializeField] private RectTransform _chatContent;
        [SerializeField] private Transform _tokensContainer;
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private Button _sendButton;
        [SerializeField] private Button _stopButton;

        [Header("Prefabs")]
        [SerializeField] private ChatBubble _chatBubblePrefab;
        [SerializeField] private HelpTokenTile _helpTokenPrefab;

        [Header("Cooperation Colors")]
        [SerializeField] private Color _coopLowColor  = new Color(1f, 0.15f, 0.25f, 1f);
        [SerializeField] private Color _coopMidColor  = new Color(1f, 0.7f, 0.2f, 1f);
        [SerializeField] private Color _coopHighColor = new Color(0.1f, 0.9f, 0.5f, 1f);

        public event Action<NPCProfile> InterrogationSucceeded;
        public event Action<NPCProfile> InterrogationFailed;
        public event Action<NPCProfile, bool> InterrogationClosed;
        /// <summary>A new encounter began (chat cleared). Assist panels refresh their help here.</summary>
        public event Action EncounterStarted;
        /// <summary>A player turn ended, with or without an NPC answer.</summary>
        public event Action TurnFinished;

        private IInferenceEngine _engine;
        private InterrogationChatView _chatView;
        private InterrogationCooperationBar _coopBar;
        private InterrogationSessionResetter _sessionResetter;
        private InterrogationStatusPresenter _statusPresenter;
        private CancellationTokenSource _cts;
        private float _cooperationLevel = 0.5f;
        private InterrogationLoadoutEffects _loadoutEffects = new InterrogationLoadoutEffects(null, null);
        private bool _isGenerating;
        private bool _resultEmitted;
        private bool _interrogationSucceeded;
        private bool _interrogationFailed;
        private bool _canExit;
        private int _npcResponseCount;
        private readonly List<string> _conversationHistory = new List<string>();

        public NPCProfile NpcProfile => _npcProfile;
        public float CooperationLevel => _cooperationLevel;
        public bool HasResult => _resultEmitted;
        public bool HasSuccessfulResult => _interrogationSucceeded;
        public bool HasFailedResult => _interrogationFailed;
        public bool CanExit => _canExit;
        public bool IsInterrogationVisible => IsUiVisible();
        public bool IsGenerating => _isGenerating;
        public string NpcDisplayName => ActiveNpcName;
        public IReadOnlyList<string> ConversationHistory => _conversationHistory;
        public TMP_InputField InputField => _inputField;
        public IInferenceEngine Engine { get { ResolveEngine(); return _engine; } }

        private string ActiveNpcName =>
            _npcProfile != null && !string.IsNullOrWhiteSpace(_npcProfile.DisplayName)
                ? _npcProfile.DisplayName : _npcName;

        // ── Lifecycle ────────────────────────────────────────────────────

        private void Awake()
        {
            ResolveEngine();
            ResolveCaseController();
            ResolveUiRoot();

            _chatView = new InterrogationChatView(_chatBubblePrefab, _chatContent, _chatScroll, this);
            _coopBar = new InterrogationCooperationBar(
                _cooperationBar, _cooperationFill, _cooperationLabel,
                _coopLowColor, _coopMidColor, _coopHighColor);
            _sessionResetter = new InterrogationSessionResetter(_resetModelSessionOnNewEncounter);
            _statusPresenter = new InterrogationStatusPresenter(new InterrogationStatusPresenter.Refs
            {
                StatusLabel = _statusLabel,
                SendButton = _sendButton,
                StopButton = _stopButton,
                InputField = _inputField
            });

            ApplyNpcProfileDefaults();

            if (_sendButton != null) _sendButton.onClick.AddListener(OnSend);
            if (_stopButton != null)
            {
                _stopButton.onClick.AddListener(OnStopOrExit);
                _stopButton.gameObject.SetActive(false);
            }

            _coopBar.SetLevel(_cooperationLevel);
            SpawnHelpTokens();
            ResetUI();
            LogMissingSetupReferences();
        }

        private void Update()
        {
            ResolveEngine();
            ResolveCaseController();

            var kb = Keyboard.current;
            if (kb != null && kb[Key.Enter].wasPressedThisFrame && !kb[Key.LeftShift].isPressed
                && _inputField != null && _inputField.isFocused)
                OnSend();

            _statusPresenter.RefreshStatusLabel(Snapshot());
            _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed);
        }

        private void OnDestroy()
        {
            if (_sendButton != null) _sendButton.onClick.RemoveListener(OnSend);
            if (_stopButton != null) _stopButton.onClick.RemoveListener(OnStopOrExit);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public void BeginInterrogation(NPCProfile npcProfile)
        {
            bool sameNpc = npcProfile == null || npcProfile == _npcProfile;

            if (sameNpc && IsUiVisible())
            {
                if (_inputField != null && !_interrogationFailed) _inputField.ActivateInputField();
                if (!_resultEmitted) return;
            }

            if (npcProfile != null) _npcProfile = npcProfile;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            SetUiVisible(true);
            StartNewEncounter();
        }

        // ── Encounter setup ──────────────────────────────────────────────

        private void StartNewEncounter()
        {
            _cts?.Cancel();
            ResolveEngine();
            _isGenerating = false;
            _canExit = false;
            _npcResponseCount = 0;
            _interrogationSucceeded = false;
            _interrogationFailed = false;
            _conversationHistory.Clear();
            _sessionResetter.MarkNewEncounter();
            _sessionResetter.TryResetSilently(_engine, nameof(InterrogationGameUI));
            _chatView.Clear();
            ApplyNpcProfileDefaults();
            _coopBar.SetLevel(_cooperationLevel);
            SpawnHelpTokens();
            ResetUI();
            if (_inputField != null) _inputField.ActivateInputField();
            EncounterStarted?.Invoke();
        }

        private void ResetUI()
        {
            if (_npcNameLabel != null)
                _npcNameLabel.text = $"// SUSPECT: {ActiveNpcName.ToUpper()}";
            if (_inputField != null) _inputField.text = "";
            _resultEmitted = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
            _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed);
        }

        private void ApplyNpcProfileDefaults()
        {
            _loadoutEffects = new InterrogationLoadoutEffects(
                ShardLoadoutSession.Current, _npcProfile != null ? _npcProfile.FactionTag : null);
            if (_npcProfile == null) return;
            _cooperationLevel = Mathf.Clamp01(_npcProfile.StartingCooperation + _loadoutEffects.StartingBonus);
            string modules = _loadoutEffects.StartMessage();
            if (!string.IsNullOrEmpty(modules)) _chatView.Add(ChatBubble.Role.Grammar, modules);
        }

        private void SpawnHelpTokens()
        {
            if (_tokensContainer == null || _helpTokenPrefab == null) return;
            foreach (Transform child in _tokensContainer) Destroy(child.gameObject);

            foreach (var token in _availableTokens)
            {
                if (token == null) continue;
                var tile = Instantiate(_helpTokenPrefab, _tokensContainer);
                tile.gameObject.SetActive(true);
                tile.Setup(token);
                tile.OnTokenClicked += OnTokenInsert;
            }
        }

        // ── Send / receive loop ──────────────────────────────────────────

        private async void OnSend()
        {
            if (_inputField == null)
            {
                ReportSendBlocked("Cannot send: input field is not configured.");
                return;
            }
            string playerText = _inputField.text.Trim();
            if (string.IsNullOrEmpty(playerText)) return;

            if (!ValidateEngineCanRespond(out string blockedReason))
            {
                ReportSendBlocked(blockedReason);
                _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed);
                return;
            }
            if (!_sessionResetter.EnsureReset(_engine, ReportSendBlocked))
            {
                _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed);
                return;
            }

            _inputField.text = "";
            _chatView.Add(ChatBubble.Role.Player, playerText);
            _conversationHistory.Add($"G3MM4: \"{playerText}\"");

            _isGenerating = true;
            _statusPresenter.UpdateSendStopButtons(true, _canExit);

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            try
            {
                var ctx = BuildTurnContext(playerText);
                string prompt = InterrogationPromptBuilder.Build(ctx);

                var response = await _engine.GenerateStructuredAsync<InterrogationResponse>(
                    prompt, InterrogationResponse.JsonSchema, _cts.Token);

                ProcessResponse(response, ctx.IsEidolonActive, playerText);
            }
            catch (OperationCanceledException)
            {
                _chatView.Add(ChatBubble.Role.Grammar, "Response interrupted.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[InterrogationGameUI] Inference failed: {ex}", this);
                _chatView.Add(ChatBubble.Role.Grammar, $"The inference channel failed: {ex.Message}");
            }

            _isGenerating = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
            _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed);
            TurnFinished?.Invoke();
        }

        /// <summary>Sends a line chosen outside the input field (Easy-mode options).</summary>
        public void SubmitPlayerLine(string text)
        {
            if (_inputField == null || string.IsNullOrWhiteSpace(text)) return;
            _inputField.text = text;
            OnSend();
        }

        private bool ValidateEngineCanRespond(out string blockedReason)
        {
            blockedReason = null;
            if (_isGenerating) { blockedReason = $"{ActiveNpcName} is still responding."; return false; }
            ResolveEngine();
            if (_engine == null) { blockedReason = "Inference engine is not configured."; return false; }
            if (_engine.State != ModelLoadState.Ready)
            {
                blockedReason = _engine.State == ModelLoadState.Failed && !string.IsNullOrWhiteSpace(_engine.LastError)
                    ? $"Inference engine failed: {_engine.LastError}"
                    : $"Inference engine is {_engine.State}. Wait for it to finish loading.";
                return false;
            }
            if (_engine.IsGenerating) { blockedReason = $"{ActiveNpcName} is still responding."; return false; }
            return true;
        }

        private InterrogationTurnContext BuildTurnContext(string playerText) =>
            new InterrogationTurnContext(
                _npcProfile, _npcName, _systemPrompt,
                _conversationHistory, _caseController,
                _cooperationLevel, _interrogationSucceeded,
                _revealCaseTruthAtMaxCooperation, playerText,
                ShardLoadoutSession.Current);

        private void ProcessResponse(InterrogationResponse response, bool eidolonActive, string playerText)
        {
            string npcDialogue = response != null ? response.npc_dialogue : "";
            if (!string.IsNullOrWhiteSpace(npcDialogue))
            {
                _chatView.Add(ChatBubble.Role.Npc, npcDialogue);
                _conversationHistory.Add($"NPC: \"{npcDialogue}\"");
                RegisterNpcResponse();
            }
            else
            {
                Debug.LogWarning("[InterrogationGameUI] Inference returned an empty npc_dialogue.", this);
                _chatView.Add(ChatBubble.Role.Grammar,
                    "The model returned an empty NPC response. Try asking again.");
            }

            string feedback = InterrogationGrammarFilter.ForDisplay(
                response != null ? response.grammar_feedback : "", eidolonActive);
            if (!string.IsNullOrWhiteSpace(feedback))
                _chatView.Add(ChatBubble.Role.Grammar, feedback);

            float tension = response != null ? Mathf.Clamp(response.tension_level, -1f, 1f) : 0f;
            _cooperationLevel = Mathf.Clamp01(_cooperationLevel
                + _loadoutEffects.AdjustCooperationDelta(tension * 0.15f)
                + CreditShardUsage(playerText, tension));
            _coopBar.SetLevel(_cooperationLevel);

            if (!_interrogationSucceeded && _cooperationLevel >= 1f)
            {
                _chatView.Add(ChatBubble.Role.Grammar,
                    $"-- COOPERATION MAXED -- {ActiveNpcName} will now answer directly. You may continue or exit.");
                EmitResult(success: true);
            }
            else if (!_interrogationFailed && _cooperationLevel <= 0f)
            {
                _chatView.Add(ChatBubble.Role.Grammar,
                    "-- TRUST BROKEN -- NPC refuses to talk. Exit and try again later.");
                EmitResult(success: false);
            }
        }

        private float CreditShardUsage(string playerText, float tension)
        {
            var credited = new List<RuneShard>();
            float bonus = _loadoutEffects.CreditShardUsage(playerText, tension, credited);
            string line = InterrogationLoadoutEffects.UsageMessage(credited, bonus);
            if (!string.IsNullOrEmpty(line)) _chatView.Add(ChatBubble.Role.Grammar, line);
            return bonus;
        }

        private void RegisterNpcResponse()
        {
            _npcResponseCount++;
            if (_allowExitAfterFirstResponse && !_canExit && !_interrogationFailed)
                _canExit = true;
        }

        private void EmitResult(bool success)
        {
            if (_resultEmitted) return;
            _resultEmitted = true;
            _interrogationSucceeded = success;
            _interrogationFailed = !success;
            _canExit = true;

            if (success) InterrogationSucceeded?.Invoke(_npcProfile);
            else         InterrogationFailed?.Invoke(_npcProfile);
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
        }

        // ── Stop / exit ──────────────────────────────────────────────────

        private void OnStopOrExit()
        {
            if (_canExit && !_isGenerating) { CloseInterrogation(); return; }
            OnStop();
        }

        private void OnStop()
        {
            _cts?.Cancel();
            _isGenerating = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
        }

        private void CloseInterrogation()
        {
            bool succeeded = _interrogationSucceeded;
            NPCProfile profile = _npcProfile;
            _cts?.Cancel();
            _isGenerating = false;
            SetUiVisible(false);
            InterrogationClosed?.Invoke(profile, succeeded);
        }

        // ── UI wiring helpers ────────────────────────────────────────────

        private void OnTokenInsert(string word)
        {
            if (_inputField == null) return;
            string current = _inputField.text;
            _inputField.text = string.IsNullOrEmpty(current) ? word : current + " " + word;
            _inputField.ActivateInputField();
        }

        private void ReportSendBlocked(string message)
        {
            Debug.LogWarning($"[InterrogationGameUI] {message}", this);
            _statusPresenter.SetStatusText(message);
            _chatView?.Add(ChatBubble.Role.Grammar, message);
            if (_inputField != null) _inputField.ActivateInputField();
        }

        private InterrogationStatusPresenter.Snapshot Snapshot() =>
            new InterrogationStatusPresenter.Snapshot(
                _engine, _isGenerating, _interrogationSucceeded,
                _interrogationFailed, _canExit, ActiveNpcName);

        // ── Dependency resolution ────────────────────────────────────────

        private void SetUiVisible(bool isVisible)
        {
            ResolveUiRoot();
            if (_uiRoot != null) _uiRoot.SetActive(isVisible);
        }

        private bool IsUiVisible()
        {
            ResolveUiRoot();
            return _uiRoot != null && _uiRoot.activeInHierarchy;
        }

        private void ResolveUiRoot()
        {
            if (_uiRoot != null) return;
            Canvas canvas = null;
            if (_titleLabel != null) canvas = _titleLabel.GetComponentInParent<Canvas>(true);
            if (canvas == null && _chatContent != null) canvas = _chatContent.GetComponentInParent<Canvas>(true);
            _uiRoot = canvas != null ? canvas.gameObject : gameObject;
        }

        private void ResolveEngine()
        {
            if (_engine != null) return;
            _engine = GetComponent<InferenceEngineBase>()
                   ?? GetComponentInParent<InferenceEngineBase>()
                   ?? FindFirstObjectByType<InferenceEngineBase>(FindObjectsInactive.Include);
        }

        private void ResolveCaseController()
        {
            if (_caseController != null) return;
            _caseController = GetComponent<CaseController>()
                           ?? GetComponentInParent<CaseController>()
                           ?? FindFirstObjectByType<CaseController>(FindObjectsInactive.Include);
        }

        private void LogMissingSetupReferences()
        {
            if (_engine == null) Debug.LogError("[InterrogationGameUI] No inference engine was found for the interrogation UI.", this);
            if (_inputField == null) Debug.LogError("[InterrogationGameUI] Input field reference is missing.", this);
            if (_sendButton == null) Debug.LogError("[InterrogationGameUI] Send button reference is missing.", this);
            if (_chatContent == null) Debug.LogError("[InterrogationGameUI] Chat content reference is missing.", this);
            if (_chatBubblePrefab == null) Debug.LogError("[InterrogationGameUI] Chat bubble prefab reference is missing.", this);
        }
    }
}
