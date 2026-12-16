using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Unity's Button "Color Tint" transition: the target graphic shows its own colour
    /// (<see cref="ImageColor"/>, Unity's Image.color) multiplied by the colour of the button's
    /// current state, faded over <see cref="FadeDuration"/>. The Room 404 builders set the image
    /// colour and the normal colour to the same value, so a resting button shows that colour squared.
    /// Put it as a child of the Button; it tints <see cref="Target"/> through SelfModulate.
    /// </summary>
    [GlobalClass]
    public partial class ButtonColorTint : Node
    {
        [Export] public BaseButton Button { get; set; }
        [Export] public CanvasItem Target { get; set; }
        [Export] public Color ImageColor { get; set; } = Colors.White;
        [Export] public Color NormalColor { get; set; } = Colors.White;
        [Export] public Color HighlightedColor { get; set; } = new(0.9607843f, 0.9607843f, 0.9607843f);
        [Export] public Color PressedColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f);
        [Export] public Color DisabledColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);
        [Export] public float FadeDuration { get; set; } = 0.1f;

        private Tween _fade;
        private Color _shown;

        public override void _EnterTree()
        {
            Button ??= GetParent() as BaseButton;
            // A Button redraws whenever its draw mode (hover, pressed, disabled) changes.
            if (Button != null) Button.Draw += OnButtonDraw;
        }

        public override void _ExitTree()
        {
            if (Button != null && IsInstanceValid(Button)) Button.Draw -= OnButtonDraw;
            _fade?.Kill();
            _fade = null;
        }

        public override void _Ready()
        {
            _shown = ImageColor * StateColor();
            if (Target != null) Target.SelfModulate = _shown;
        }

        private void OnButtonDraw()
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            Color next = ImageColor * StateColor();
            if (next == _shown) return;
            _shown = next;
            _fade?.Kill();
            if (FadeDuration <= 0f || !IsInsideTree())
            {
                Target.SelfModulate = next;
                return;
            }
            _fade = CreateTween();
            _fade.TweenProperty(Target, "self_modulate", next, FadeDuration);
        }

        private Color StateColor()
        {
            if (Button == null) return NormalColor;
            return Button.GetDrawMode() switch
            {
                BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed => PressedColor,
                BaseButton.DrawMode.Hover => HighlightedColor,
                BaseButton.DrawMode.Disabled => DisabledColor,
                _ => NormalColor,
            };
        }
    }
}
