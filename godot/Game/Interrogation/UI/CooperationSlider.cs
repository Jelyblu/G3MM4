using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Read-only stand-in for the uGUI Slider under the cooperation bar: the
    /// fill rect stretches from the left to the value and the handle sits on it,
    /// moved through anchors as Unity's Slider did.
    /// </summary>
    [GlobalClass]
    public partial class CooperationSlider : Range
    {
        [Export] public Control FillRect { get; set; }
        [Export] public Control HandleRect { get; set; }

        public override void _EnterTree() => ValueChanged += OnValueChanged;

        public override void _ExitTree() => ValueChanged -= OnValueChanged;

        public override void _Ready() => OnValueChanged(Value);

        private void OnValueChanged(double value)
        {
            float t = (float)Ratio;
            if (FillRect != null) FillRect.AnchorRight = t;
            if (HandleRect != null)
            {
                HandleRect.AnchorLeft = t;
                HandleRect.AnchorRight = t;
            }
        }
    }
}
