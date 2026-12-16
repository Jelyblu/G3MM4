using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Game.Cases;
using G3MM4.Game.Inference;
using G3MM4.Game.Interrogation;
using G3MM4.Inference;
using G3MM4.Interrogation;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Main controller for the interrogation minigame UI. Coordinates the
    /// send loop, session state, and result signaling. Prompt building,
    /// chat rendering, cooperation display, session reset, and status
    /// presentation are delegated to focused helpers. Unity kept it on the
    /// engine GameObject next to the Canvas; here it is the root of the
    /// <c>InterrogationUI</c> scene and shows or hides <see cref="UiRoot"/>.
    /// Split in three files: lifecycle (this), the turn loop and the wiring.
    /// </summary>
    [GlobalClass]
    public partial class InterrogationGameUI : CanvasLayer
    {
        [ExportGroup("NPC Settings")]
        /// <summary>Optional data asset. When assigned, it overrides the legacy name and prompt fields below.</summary>
        [Export] public NPCProfile NpcProfile { get; set; }
        [Export] public string NpcName { get; set; } = "Kaito";
        /// <summary>Optional case controller used to inject case facts and discovered clues into the prompt.</summary>
        [Export] public CaseController CaseController { get; set; }
        /// <summary>Allow the NPC to reveal the full case truth after cooperation reaches 100%.</summary>
        [Export] public bool RevealCaseTruthAtMaxCooperation { get; set; } = true;
        /// <summary>Allow this encounter to be closed after the NPC has answered at least once, even without max cooperation.</summary>
        [Export] public bool AllowExitAfterFirstResponse { get; set; }
        /// <summary>Clear the model's conversation/session state whenever a new interrogation encounter starts.</summary>
        [Export] public bool ResetModelSessionOnNewEncounter { get; set; } = true;
        [Export(PropertyHint.MultilineText)] public string SystemPrompt { get; set; } =
            "You are {NPC}, a hostile cyberpunk informant in a neon-lit bar. " +
            "You distrust corporate agents. The player is trying to extract " +
            "information about Server Zeta. Always respond in English, in character. " +
            "Score tension_level negatively when the player is rude OR when their " +
            "English grammar is clearly wrong; positively when they are respectful " +
            "and grammatically correct. " +
            "If the player's English has a clear grammar mistake, give a very short " +
            "correction in grammar_feedback (in English, one sentence). " +
            "If grammar is fine, leave grammar_feedback as an empty string.";
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("Help Tokens")]
        [Export] public Godot.Collections.Array<HelpToken> AvailableTokens { get; set; } = new();

        [ExportGroup("UI References")]
        [Export] public CanvasItem UiRoot { get; set; }
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label NpcNameLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Godot.Range CooperationBar { get; set; }
        [Export] public CanvasItem CooperationFill { get; set; }
        [Export] public Label CooperationLabel { get; set; }
        [Export] public ScrollContainer ChatScroll { get; set; }
        [Export] public Container ChatContent { get; set; }
        [Export] public Container TokensContainer { get; set; }
        [Export] public LineEdit InputField { get; set; }
        [Export] public BaseButton SendButton { get; set; }
        [Export] public BaseButton StopButton { get; set; }
        [Export] public Label StopButtonLabel { get; set; }

        [ExportGroup("Scenes")]
        [Export] public PackedScene ChatBubbleScene { get; set; }
        [Export] public PackedScene HelpTokenScene { get; set; }

        [ExportGroup("Cooperation Colors")]
        [Export] public Color CoopLowColor { get; set; } = new Color(1f, 0.15f, 0.25f, 1f);
        [Export] public Color CoopMidColor { get; set; } = new Color(1f, 0.7f, 0.2f, 1f);
        [Export] public Color CoopHighColor { get; set; } = new Color(0.1f, 0.9f, 0.5f, 1f);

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

        public float CooperationLevel => _cooperationLevel;
        public bool HasResult => _resultEmitted;
        public bool HasSuccessfulResult => _interrogationSucceeded;
        public bool HasFailedResult => _interrogationFailed;
        public bool CanExit => _canExit;
        public bool IsInterrogationVisible => IsUiVisible();
        public bool IsGenerating => _isGenerating;
        public string NpcDisplayName => ActiveNpcName;
        public IReadOnlyList<string> ConversationHistory => _conversationHistory;
        public IReadOnlyList<ChatBubble> ChatBubbles => _chatView?.Bubbles;
        /// <summary>Set by the assist panel in Easy and Medium, where lines are built by tapping.</summary>
        public bool InputReadOnly { get; set; }
        public IInferenceEngine Engine { get { ResolveEngine(); return _engine; } }

        private string ActiveNpcName =>
            NpcProfile != null && !string.IsNullOrWhiteSpace(NpcProfile.DisplayName)
                ? NpcProfile.DisplayName : NpcName;

        // ── Lifecycle ────────────────────────────────────────────────────

        public override void _EnterTree()
        {
            if (SendButton != null) SendButton.Pressed += OnSend;
            if (StopButton != null) StopButton.Pressed += OnStopOrExit;
            if (InputField != null) InputField.TextSubmitted += OnInputSubmitted;
        }

        public override void _ExitTree()
        {
            if (SendButton != null) SendButton.Pressed -= OnSend;
            if (StopButton != null) StopButton.Pressed -= OnStopOrExit;
            if (InputField != null) InputField.TextSubmitted -= OnInputSubmitted;
        }

        public override void _Ready()
        {
            ResolveEngine();
            ResolveCaseController();

            _chatView = new InterrogationChatView(ChatBubbleScene, ChatContent, ChatScroll);
            _coopBar = new InterrogationCooperationBar(
                CooperationBar, CooperationFill, CooperationLabel, CoopLowColor, CoopMidColor, CoopHighColor);
            _sessionResetter = new InterrogationSessionResetter(ResetModelSessionOnNewEncounter);
            _statusPresenter = new InterrogationStatusPresenter(new InterrogationStatusPresenter.Refs
            {
                StatusLabel = StatusLabel,
                SendButton = SendButton,
                StopButton = StopButton,
                StopButtonLabel = StopButtonLabel,
                InputField = InputField
            });

            ApplyNpcProfileDefaults();
            if (StopButton != null) StopButton.Visible = false;

            _coopBar.SetLevel(_cooperationLevel);
            SpawnHelpTokens();
            ResetUI();
            LogMissingSetupReferences();
        }

        public override void _Process(double delta)
        {
            ResolveEngine();
            ResolveCaseController();
            _statusPresenter.RefreshStatusLabel(InterrogationStatusText.Compose(
                _engine, _isGenerating, _interrogationSucceeded, _interrogationFailed));
            RefreshInteraction();
        }

        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public void BeginInterrogation(NPCProfile npcProfile)
        {
            bool sameNpc = npcProfile == null || npcProfile == NpcProfile;

            if (sameNpc && IsUiVisible())
            {
                if (!_interrogationFailed) ActivateInputField();
                if (!_resultEmitted) return;
            }

            if (npcProfile != null) NpcProfile = npcProfile;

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
            _sessionResetter.TryResetSilently(_engine, GD.PushWarning, nameof(InterrogationGameUI));
            _chatView.Clear();
            ApplyNpcProfileDefaults();
            _coopBar.SetLevel(_cooperationLevel);
            SpawnHelpTokens();
            ResetUI();
            ActivateInputField();
            EncounterStarted?.Invoke();
        }

        private void ResetUI()
        {
            if (NpcNameLabel != null)
                NpcNameLabel.Text = $"// SUSPECT: {ActiveNpcName.ToUpperInvariant()}";
            if (InputField != null) InputField.Text = "";
            _resultEmitted = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
            RefreshInteraction();
        }

        private void ApplyNpcProfileDefaults()
        {
            _loadoutEffects = new InterrogationLoadoutEffects(
                ShardLoadoutSession.Current, NpcProfile != null ? NpcProfile.FactionTag : null);
            if (NpcProfile == null) return;
            _cooperationLevel = Math.Clamp(NpcProfile.StartingCooperation + _loadoutEffects.StartingBonus, 0f, 1f);
            string modules = _loadoutEffects.StartMessage();
            if (!string.IsNullOrEmpty(modules)) _chatView.Add(ChatBubble.Role.Grammar, modules);
        }

        private void RefreshInteraction() =>
            _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed, InputReadOnly);
    }
}
