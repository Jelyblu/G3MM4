using G3MM4.Cases;
using G3MM4.Game.Reconstruction.UI;
using G3MM4.Reconstruction;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Connects the case flow to the simulation panel: when the current
    /// objective is ReconstructScene it opens that objective's puzzle, and a
    /// correct reconstruction completes the objective.
    /// </summary>
    [GlobalClass]
    public partial class CaseReconstructionBinder : Node
    {
        [Export] public CaseController CaseController { get; set; }
        [Export] public ReconstructionGameUI ReconstructionUI { get; set; }

        /// <summary>Open the panel by itself when a ReconstructScene objective becomes current. Turn off to open it from a world object instead.</summary>
        [Export] public bool OpenOnObjective { get; set; } = true;
        [Export] public bool AdvanceObjectiveOnSuccess { get; set; } = true;
        /// <summary>The panel waits to open while any of these is visible, so it never covers an interrogation mid-sentence.</summary>
        [Export] public Godot.Collections.Array<CanvasItem> WaitWhileVisible { get; set; } = new();

        /// <summary>Shown only while the objective is ReconstructScene and the panel is closed, so a closed or failed simulation can be reopened.</summary>
        [Export] public CanvasItem ReopenButton { get; set; }

        private bool _openPending;
        private ReconstructionGameUI _subscribedUi;
        private CaseController _subscribedController;

        // Awake + OnEnable.
        public override void _EnterTree()
        {
            CaseController = CaseController.Resolve(this, CaseController);
            ReconstructionUI ??= GetTree().GetFirstNodeInGroup(ReconstructionGameUI.Group) as ReconstructionGameUI;

            if (CaseController != null)
            {
                _subscribedController = CaseController;
                _subscribedController.ObjectiveChanged += HandleObjectiveChanged;
            }
            if (ReconstructionUI != null)
            {
                _subscribedUi = ReconstructionUI;
                _subscribedUi.ReconstructionSucceeded += HandleSuccess;
            }
        }

        public override void _ExitTree()
        {
            if (_subscribedController != null && IsInstanceValid(_subscribedController))
                _subscribedController.ObjectiveChanged -= HandleObjectiveChanged;
            if (_subscribedUi != null && IsInstanceValid(_subscribedUi))
                _subscribedUi.ReconstructionSucceeded -= HandleSuccess;
            _subscribedController = null;
            _subscribedUi = null;
        }

        // Start: the case may have reached the objective before this binder subscribed.
        public override void _Ready()
        {
            if (HasController() && CaseController.State.IsStarted && !CaseController.State.IsCompleted)
                HandleObjectiveChanged(CaseController.State.CurrentObjective);
        }

        public override void _Process(double delta)
        {
            if (ReopenButton != null && IsInstanceValid(ReopenButton))
                ReopenButton.Visible = CaseReconstructionRules.ShouldShowReopen(
                    HasController() ? CaseController.State : null, HasUi(), HasUi() && ReconstructionUI.IsOpen);

            if (!_openPending || AnyBlockerVisible()) return;
            _openPending = false;
            OpenCurrentPuzzle();
        }

        /// <summary>Opens the current objective's puzzle. Wire this to a world button or object when OpenOnObjective is off.</summary>
        public void OpenCurrentPuzzle()
        {
            if (!HasUi() || !HasController() || !CaseReconstructionRules.IsReconstructionCurrent(CaseController.State))
                return;

            CaseObjective objective = CaseController.State.CurrentObjective;
            if (objective.ReconstructionPuzzle == null)
            {
                GD.PushWarning($"[CaseReconstructionBinder] Objective '{objective.ObjectiveId}' has no ReconstructionPuzzle assigned.");
                return;
            }
            ReconstructionUI.Open(objective.ReconstructionPuzzle);
        }

        private void HandleObjectiveChanged(CaseObjective objective)
        {
            _openPending = CaseReconstructionRules.ShouldOpenOnObjective(OpenOnObjective, objective);
        }

        private bool AnyBlockerVisible()
        {
            if (WaitWhileVisible == null) return false;
            foreach (var blocker in WaitWhileVisible)
                if (blocker != null && IsInstanceValid(blocker) && blocker.IsVisibleInTree()) return true;
            return false;
        }

        private void HandleSuccess(IReconstructionPuzzle puzzle)
        {
            if (!HasController()) return;
            if (CaseReconstructionRules.ShouldCompleteOnSuccess(AdvanceObjectiveOnSuccess, CaseController.State, puzzle))
                CaseController.CompleteCurrentObjective();
        }

        private bool HasController() => CaseController != null && IsInstanceValid(CaseController);
        private bool HasUi() => ReconstructionUI != null && IsInstanceValid(ReconstructionUI);
    }
}
