using G3MM4.Cases;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Screen-space banner label that mirrors the current
    /// <see cref="CaseObjective.Title"/> as the case advances. Subscribes
    /// to <see cref="CaseController.ObjectiveChanged"/> +
    /// <see cref="CaseController.CaseCompleted"/> so the text is always
    /// live without polling. The label is a RichTextLabel because the
    /// texts carry colour tags (BBCode here, TMP rich text in Unity).
    /// </summary>
    [GlobalClass]
    public partial class CaseObjectiveBannerUpdater : Node
    {
        [Export] public CaseController CaseController { get; set; }
        [Export] public RichTextLabel Label { get; set; }

        /// <summary>Text shown when the case has been marked completed.</summary>
        [Export] public string CompletedText { get; set; } = "Case closed. Return to the Lobby to record the outcome.";

        /// <summary>Text shown while the case hasn't started yet.</summary>
        [Export] public string IdleText { get; set; } = "Objective: — awaiting case start —";

        /// <summary>How the current objective is shown; {0} is the objective title.</summary>
        [Export] public string ObjectiveFormat { get; set; } = "Objective: {0}";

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
            if (Label == null || !IsInstanceValid(Label)) return;
            if (CaseController == null || !IsInstanceValid(CaseController) || !CaseController.State.IsStarted)
            {
                Label.Text = IdleText;
                return;
            }
            if (CaseController.State.IsCompleted)
            {
                Label.Text = CompletedText;
                return;
            }
            var current = CaseController.State.CurrentObjective;
            // TMP showed '[' as text; in BBCode it opens a tag, so the title is escaped.
            Label.Text = string.Format(ObjectiveFormat, (current.Title ?? "").Replace("[", "[lb]"));
        }
    }
}
