using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Unity's Selectable "Color Tint" transition: multiplies the button's target graphic by a colour
    /// per state (normal, hover, pressed, disabled). Put it under the BaseButton; it tints
    /// <see cref="Target"/> through <c>Modulate</c>, leaving <c>SelfModulate</c> free for the graphic's own
    /// colour (Unity's Image.color), so the two multiply as in Unity. The 0.1 s fade is not reproduced.
    /// </summary>
    [GlobalClass]
    public partial class ButtonColorTint : Node
    {
        [Export] public CanvasItem Target { get; set; }
        [Export] public Color NormalColor { get; set; } = Colors.White;
        [Export] public Color HighlightedColor { get; set; } = new(0.9607843f, 0.9607843f, 0.9607843f);
        [Export] public Color PressedColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f);
        [Export] public Color DisabledColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);

        private BaseButton _button;
        private bool _hovered;
        private bool _disabled;

        public override void _EnterTree()
        {
            _button = GetParent() as BaseButton;
            if (_button == null) return;
            _button.MouseEntered += OnEnter;
            _button.MouseExited += OnExit;
            _button.ButtonDown += Apply;
            _button.ButtonUp += Apply;
            _button.VisibilityChanged += OnVisibilityChanged;
        }

        public override void _ExitTree()
        {
            if (_button == null || !IsInstanceValid(_button)) return;
            _button.MouseEntered -= OnEnter;
            _button.MouseExited -= OnExit;
            _button.ButtonDown -= Apply;
            _button.ButtonUp -= Apply;
            _button.VisibilityChanged -= OnVisibilityChanged;
        }

        public override void _Ready()
        {
            _disabled = _button != null && _button.Disabled;
            Apply();
        }

        // BaseButton has no signal for Disabled; a cheap poll keeps scripts free to just set it.
        public override void _Process(double delta)
        {
            if (_button == null || _button.Disabled == _disabled) return;
            _disabled = _button.Disabled;
            Apply();
        }

        private void OnEnter() { _hovered = true; Apply(); }
        private void OnExit() { _hovered = false; Apply(); }

        private void OnVisibilityChanged()
        {
            if (_button.IsVisibleInTree()) return;
            _hovered = false;
            Apply();
        }

        private void Apply()
        {
            if (Target == null || !IsInstanceValid(Target) || _button == null) return;
            Target.Modulate = _button.Disabled ? DisabledColor
                : _button.IsPressed() ? PressedColor
                : _hovered ? HighlightedColor
                : NormalColor;
        }
    }
}
