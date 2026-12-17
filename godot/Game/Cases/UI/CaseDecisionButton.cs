using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// One ending button of the decision panel: a press runs
    /// <see cref="CaseDecisionRunner.PickEnding"/>. Unity's scene builders baked the
    /// ending title into the label and wired the click in code; here the button is
    /// a reusable node, so it reads the title from the running case when asked to.
    /// </summary>
    [GlobalClass]
    public partial class CaseDecisionButton : Node
    {
        [Export] public CaseController CaseController { get; set; }
        [Export] public BaseButton Button { get; set; }
        [Export] public int EndingIndex { get; set; }
        /// <summary>Label that shows the ending title in capitals; leave empty to keep the label's own text.</summary>
        [Export] public Label TitleLabel { get; set; }

        private CaseController _bound;

        public override void _EnterTree()
        {
            if (Button != null) Button.Pressed += Pick;
            CaseController = CaseController.Resolve(this, CaseController);
            _bound = CaseController;
            if (_bound != null) _bound.CaseStarted += HandleCaseStarted;
        }

        public override void _Ready() => ApplyTitle();

        public override void _ExitTree()
        {
            if (Button != null && IsInstanceValid(Button)) Button.Pressed -= Pick;
            if (_bound != null && IsInstanceValid(_bound)) _bound.CaseStarted -= HandleCaseStarted;
            _bound = null;
        }

        private void Pick() => CaseDecisionRunner.PickEnding(CaseController.Resolve(this, CaseController), EndingIndex);

        private void HandleCaseStarted(CaseData _) => ApplyTitle();

        // Unity's builders made one button per ending the case has, so a case with fewer
        // endings than the panel has buttons hides the extra ones.
        private void ApplyTitle()
        {
            var endings = CaseController?.CaseData?.Endings;
            if (endings == null) return;
            bool exists = EndingIndex >= 0 && EndingIndex < endings.Count && endings[EndingIndex] != null;
            if (Button != null) Button.Visible = exists;
            if (exists && TitleLabel != null) TitleLabel.Text = endings[EndingIndex].Title.ToUpperInvariant();
        }
    }
}
