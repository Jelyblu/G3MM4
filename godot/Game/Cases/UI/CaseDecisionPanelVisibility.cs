using G3MM4.Cases;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Shows the assigned panel only when the case's current objective is
    /// <see cref="CaseObjectiveType.MakeDecision"/>. Hides it otherwise
    /// (including after the case completes). Subscribes to the controller's
    /// events so it never polls. Unlike Unity, where a component on the
    /// panel stopped listening once the panel was deactivated, a hidden
    /// Godot node stays in the tree, so this can live on the panel itself.
    /// </summary>
    [GlobalClass]
    public partial class CaseDecisionPanelVisibility : Node
    {
        [Export] public CaseController CaseController { get; set; }
        [Export] public CanvasItem Panel { get; set; }

        private CaseController _bound;

        public override void _EnterTree()
        {
            CaseController = CaseController.Resolve(this, CaseController);
            if (CaseController == null) return;
            _bound = CaseController;
            _bound.CaseStarted += HandleCaseStarted;
            _bound.ObjectiveChanged += HandleObjectiveChanged;
            _bound.CaseCompleted += HandleCaseCompleted;
            Render();
        }

        public override void _ExitTree()
        {
            if (_bound == null || !IsInstanceValid(_bound)) return;
            _bound.CaseStarted -= HandleCaseStarted;
            _bound.ObjectiveChanged -= HandleObjectiveChanged;
            _bound.CaseCompleted -= HandleCaseCompleted;
            _bound = null;
        }

        private void HandleCaseStarted(CaseData _) => Render();
        private void HandleObjectiveChanged(CaseObjective _) => Render();
        private void HandleCaseCompleted(CaseData _) => Render();

        private void Render()
        {
            if (Panel == null || !IsInstanceValid(Panel)) return;
            if (CaseController == null || !IsInstanceValid(CaseController)
                || !CaseController.State.IsStarted || CaseController.State.IsCompleted)
            {
                Panel.Visible = false;
                return;
            }
            bool decision = CaseController.State.CurrentObjective.Type == CaseObjectiveType.MakeDecision;
            Panel.Visible = decision;
        }
    }
}
