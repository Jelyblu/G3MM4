using G3MM4.Game.Shared.UI;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// The decision panel's frame. Unity's scene builders baked a case-specific header
    /// ("Decide the Loom's fate" in Case02, "Decide what happens to the furnace" in Case03)
    /// into each scene; here the panel is one reusable scene, so each case scene sets
    /// <see cref="HeaderText"/> on its instance.
    /// </summary>
    [Tool]
    [GlobalClass]
    public partial class CaseDecisionPanel : SlicedImage
    {
        private string _headerText = "";

        [Export] public Label HeaderLabel { get; set; }

        /// <summary>World text (English) shown above the ending buttons.</summary>
        [Export(PropertyHint.MultilineText)]
        public string HeaderText
        {
            get => _headerText;
            set { _headerText = value ?? ""; ApplyHeader(); }
        }

        public override void _Ready()
        {
            base._Ready();
            ApplyHeader();
        }

        private void ApplyHeader()
        {
            if (HeaderLabel != null && IsInstanceValid(HeaderLabel)) HeaderLabel.Text = _headerText;
        }
    }
}
