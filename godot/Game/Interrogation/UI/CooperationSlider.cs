using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Read-only slider under the cooperation bar: the fill rect stretches from
    /// the left to the value and the handle sits on it, both moved through anchors
    /// so they follow the bar's size.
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
