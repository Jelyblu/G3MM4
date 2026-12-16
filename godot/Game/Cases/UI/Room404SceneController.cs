using G3MM4.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Coordinates the Room 404 scene: renders objective/truth/context
    /// labels, orchestrates the Eidolon-404 companion conversation, and
    /// exposes the final expose/protect decision. Delegates text rendering
    /// to <see cref="Room404TextBuilder"/>, the decision panel to
    /// <see cref="Room404DecisionFlow"/>, and the Eidolon session lifecycle
    /// to <see cref="Room404EidolonSession"/>.
    /// </summary>
    [GlobalClass]
    public partial class Room404SceneController : Node
    {
        [ExportGroup("References")]
        [Export] public CaseController CaseController { get; set; }
        [Export] public CanvasItem SolutionPanel { get; set; }
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label ObjectiveLabel { get; set; }
        [Export] public Label TruthLabel { get; set; }
        [Export] public Label ContextLabel { get; set; }
        [Export] public BaseButton ReturnButton { get; set; }

        [ExportGroup("Eidolon Interrogation")]
        [Export] public NPCProfile EidolonProfile { get; set; }
        [Export] public InterrogationGameUI EidolonInterrogationUI { get; set; }
        [Export] public BaseButton TalkToEidolonButton { get; set; }

        [ExportGroup("Decision")]
        [Export] public CanvasItem DecisionPanel { get; set; }
        [Export] public Label DecisionStatusLabel { get; set; }
        [Export] public Label EndingLabel { get; set; }
        [Export] public BaseButton ExposeButton { get; set; }
        [Export] public BaseButton ProtectButton { get; set; }
        [Export] public string ExposeEndingId { get; set; } = "loyal_to_chaos";
        [Export] public string ProtectEndingId { get; set; } = "metal_heart";
        [Export] public bool CompleteCaseAfterDecision { get; set; } = true;

        [ExportGroup("Scene")]
        /// <summary>Unity loaded the scene by name; Godot needs the file. Empty: just hide the solution panel.</summary>
        [Export(PropertyHint.File, "*.tscn")] public string ReturnScenePath { get; set; } = "res://Scenes/Cases/Case01Test.tscn";

        private Room404EidolonSession _eidolonSession;
        private Room404DecisionFlow _decisionFlow;

        public override void _EnterTree()
        {
            EnsureHelpers();
            if (ReturnButton != null) ReturnButton.Pressed += ReturnToInvestigation;
            if (TalkToEidolonButton != null) TalkToEidolonButton.Pressed += BeginEidolonConversation;
            if (ExposeButton != null) ExposeButton.Pressed += ChooseExpose;
            if (ProtectButton != null) ProtectButton.Pressed += ChooseProtect;
            _eidolonSession.ConversationCompleted += Refresh;
            // Unity subscribed in OnEnable, so a reparent must not lose the close handler.
            SubscribeEidolonSession();
        }

        public override void _Ready()
        {
            // Siblings later in the scene enter the tree after us; look the UI up again now.
            SubscribeEidolonSession();
            Refresh();
        }

        public override void _ExitTree()
        {
            if (ReturnButton != null) ReturnButton.Pressed -= ReturnToInvestigation;
            if (TalkToEidolonButton != null) TalkToEidolonButton.Pressed -= BeginEidolonConversation;
            if (ExposeButton != null) ExposeButton.Pressed -= ChooseExpose;
            if (ProtectButton != null) ProtectButton.Pressed -= ChooseProtect;
            _eidolonSession.Unsubscribe();
            _eidolonSession.ConversationCompleted -= Refresh;
        }

        // ── Coordination ─────────────────────────────────────────────────

        public void Refresh()
        {
            ResolveReferences();

            var caseController = CaseController;
            ICaseData caseData = caseController != null
                ? (ICaseData)caseController.CaseData ?? caseController.State.Case : null;
            bool eidolonComplete = _eidolonSession.IsComplete(caseController);

            if (TitleLabel != null) TitleLabel.Text = "Room 404";
            if (ObjectiveLabel != null) ObjectiveLabel.Text = Room404TextBuilder.BuildObjective(caseController?.State, eidolonComplete);
            if (TruthLabel != null) TruthLabel.Text = Room404TextBuilder.BuildTruth(caseData, eidolonComplete);
            if (ContextLabel != null)
                ContextLabel.Text = Room404TextBuilder.BuildContext(caseController?.State, caseController?.Inventory, caseData, eidolonComplete);

            _decisionFlow.Refresh(caseController, caseData, eidolonComplete, _eidolonSession.UI != null);
        }

        // ── Actions ──────────────────────────────────────────────────────

        private void BeginEidolonConversation()
        {
            ResolveReferences();
            if (!_eidolonSession.BeginConversation(CaseController))
            {
                if (_eidolonSession.Profile == null)
                    GD.PushWarning("[Room404SceneController] Eidolon NPCProfile is not assigned.");
                if (_eidolonSession.UI == null)
                    GD.PushWarning("[Room404SceneController] Eidolon interrogation UI is not assigned.");
                return;
            }
            Refresh();
        }

        private void ChooseExpose() => AttemptChoose(ExposeEndingId);

        private void ChooseProtect() => AttemptChoose(ProtectEndingId);

        private void AttemptChoose(string endingId)
        {
            if (!_eidolonSession.IsComplete(CaseController))
            {
                if (DecisionStatusLabel != null)
                    DecisionStatusLabel.Text = "Talk to Eidolon-404 before choosing.";
                return;
            }
            _decisionFlow.Choose(CaseController, endingId);
        }

        private void ReturnToInvestigation()
        {
            if (!string.IsNullOrWhiteSpace(ReturnScenePath) && ResourceLoader.Exists(ReturnScenePath))
            {
                GetTree().ChangeSceneToFile(ReturnScenePath);
                return;
            }
            if (SolutionPanel != null) SolutionPanel.Visible = false;
        }

        // ── Setup ────────────────────────────────────────────────────────

        private void EnsureHelpers()
        {
            _eidolonSession ??= new Room404EidolonSession();
            _decisionFlow ??= new Room404DecisionFlow(new Room404DecisionFlow.Config
            {
                DecisionPanel = DecisionPanel,
                StatusLabel = DecisionStatusLabel,
                EndingLabel = EndingLabel,
                ExposeButton = ExposeButton,
                ProtectButton = ProtectButton,
                TalkToEidolonButton = TalkToEidolonButton,
                ExposeEndingId = ExposeEndingId,
                ProtectEndingId = ProtectEndingId,
                CompleteCaseAfterDecision = CompleteCaseAfterDecision
            });
        }

        private void SubscribeEidolonSession()
        {
            ResolveReferences();
            _eidolonSession.Subscribe(CaseController);
        }

        private void ResolveReferences()
        {
            if (CaseController == null || !IsInstanceValid(CaseController)) CaseController = CaseController.Active;
            _eidolonSession.Resolve(EidolonProfile, EidolonInterrogationUI, CaseController, GetTree());
        }
    }
}
