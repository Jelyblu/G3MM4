using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Game.Cases;
using G3MM4.Game.Inference;
using G3MM4.Game.Shared;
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
    /// presentation are delegated to focused helpers. It is the root of the
    /// <c>InterrogationUI</c> scene and shows or hides <see cref="UiRoot"/>.
    /// Split by responsibility: lifecycle (this), settings, the turn loop, controls and the wiring.
    /// </summary>
    [GlobalClass]
    public partial class InterrogationGameUI : CanvasLayer
    {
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
        }

        public override void _ExitTree()
        {
            if (SendButton != null) SendButton.Pressed -= OnSend;
            if (StopButton != null) StopButton.Pressed -= OnStopOrExit;
        }

        public override void _Ready()
        {
            ResolveEngine();
            ResolveCaseController();

            RequiredWire.Check(this, ReplyWaiting, nameof(ReplyWaiting));
            RequiredWire.Check(this, PlayerVoice, nameof(PlayerVoice));
            _chatView = new InterrogationChatView(ChatBubbleScene, ChatContent, ChatScroll, ReplyWaiting) { VoiceOf = VoiceFor };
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
            // Dropping the source marks a request still in flight as stale: its OnSend then leaves alone
            // the new encounter's chat, cooperation and waiting line.
            _cts?.Cancel();
            _cts = null;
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
            if (!string.IsNullOrEmpty(modules)) _chatView.Add(ChatBubble.Role.Grammar, modules, playerLanguage: true);
        }

        private void RefreshInteraction() =>
            _statusPresenter.RefreshInteractionState(_isGenerating, _interrogationFailed, InputReadOnly);
    }
}
