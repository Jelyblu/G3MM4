using G3MM4.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Button that becomes available after the Aegis-7 interrogation ends
    /// and takes the player to the Room 404 scene. Availability logic is
    /// delegated to <see cref="Room404UnlockGate"/>; this class keeps only
    /// the UI wiring and scene-load side-effect. Root of
    /// <c>Scenes/UI/Room404EntranceButton.tscn</c>.
    /// </summary>
    [GlobalClass]
    public partial class Room404EntranceButton : CanvasLayer
    {
        [ExportGroup("References")]
        [Export] public CaseController CaseController { get; set; }
        [Export] public InterrogationGameUI InterrogationUI { get; set; }
        [Export] public BaseButton Button { get; set; }
        [Export] public CanvasItem ButtonRoot { get; set; }
        [Export] public Label Label { get; set; }

        [ExportGroup("Gate")]
        [Export] public string RequiredNpcId { get; set; } = "aegis_7";
        [Export] public bool RequireInterrogationExit { get; set; } = true;
        [Export] public bool HideUntilAvailable { get; set; } = true;

        [ExportGroup("Scene")]
        /// <summary>Unity loaded the scene by name; Godot needs the file.</summary>
        [Export(PropertyHint.File, "*.tscn")] public string TargetScenePath { get; set; } = "res://Scenes/Cases/Case01Room404.tscn";
        [Export] public string ButtonText { get; set; } = "Enter Room 404";

        private Room404UnlockGate _gate;
        private bool _interrogationSucceededThisSession;
        private bool _interrogationClosedAfterSuccess;
        private InterrogationGameUI _subscribedUi;

        public override void _EnterTree()
        {
            if (Button != null) Button.Pressed += LoadRoom404;
        }

        public override void _Ready()
        {
            _gate = new Room404UnlockGate(RequiredNpcId);
            ResolveReferences();
            RefreshAvailability();
        }

        public override void _ExitTree()
        {
            if (Button != null) Button.Pressed -= LoadRoom404;
            UnsubscribeFromInterrogation();
        }

        public override void _Process(double delta)
        {
            if (Engine.GetProcessFrames() % 15 != 0) return;
            ResolveReferences();
            RefreshAvailability();
        }

        // ── Setup ────────────────────────────────────────────────────────

        private void ResolveReferences()
        {
            ButtonRoot ??= Button ?? (CanvasItem)GetChildOrNull<CanvasItem>(0);
            if (CaseController == null || !IsInstanceValid(CaseController)) CaseController = CaseController.Active;
            if (InterrogationUI == null || !IsInstanceValid(InterrogationUI))
                InterrogationUI = SceneQuery.FindFirst<InterrogationGameUI>(GetTree());
            SubscribeToInterrogation();
            if (Label != null) Label.Text = ButtonText;
        }

        // The UI may be found late (it can sit in another scene), so subscription follows the resolved reference.
        private void SubscribeToInterrogation()
        {
            if (InterrogationUI == _subscribedUi) return;
            UnsubscribeFromInterrogation();
            if (InterrogationUI == null) return;
            InterrogationUI.InterrogationSucceeded += HandleInterrogationSucceeded;
            InterrogationUI.InterrogationClosed += HandleInterrogationClosed;
            _subscribedUi = InterrogationUI;
        }

        private void UnsubscribeFromInterrogation()
        {
            if (_subscribedUi != null && IsInstanceValid(_subscribedUi))
            {
                _subscribedUi.InterrogationSucceeded -= HandleInterrogationSucceeded;
                _subscribedUi.InterrogationClosed -= HandleInterrogationClosed;
            }
            _subscribedUi = null;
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
            bool unlocked = _gate.IsUnlocked(CaseController?.State, _interrogationSucceededThisSession);
            bool exited = !RequireInterrogationExit
                       || _interrogationClosedAfterSuccess
                       || InterrogationUI == null
                       || !InterrogationUI.IsInterrogationVisible;
            bool available = unlocked && exited;

            if (ButtonRoot != null && HideUntilAvailable) ButtonRoot.Visible = available;
            if (Button != null) Button.Disabled = !available;
        }

        // ── Scene load ───────────────────────────────────────────────────

        private void LoadRoom404()
        {
            ResolveReferences();

            if (!_gate.IsUnlocked(CaseController?.State, _interrogationSucceededThisSession))
            {
                GD.PushWarning("[Room404EntranceButton] Room 404 is still locked.");
                RefreshAvailability();
                return;
            }

            EnsureRoomObjectiveIsActive();

            if (!string.IsNullOrWhiteSpace(TargetScenePath))
                GetTree().ChangeSceneToFile(TargetScenePath);
        }

        private void EnsureRoomObjectiveIsActive()
        {
            if (CaseController == null || !CaseController.State.IsStarted || CaseController.State.IsCompleted)
                return;
            if (CaseController.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc)
                CaseController.CompleteCurrentObjective();
        }
    }
}
