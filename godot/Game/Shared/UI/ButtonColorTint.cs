using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Unity's Button "Color Tint" transition: the target graphic shows its own colour
    /// (<see cref="ImageColor"/>, Unity's Image.color) multiplied by the colour of the button's
    /// current state, faded over <see cref="FadeDuration"/>. The Room 404 builders set the image
    /// colour and the normal colour to the same value, so a resting button shows that colour squared.
    /// Put it as a child of the Button; it owns <see cref="Target"/>'s SelfModulate.
    /// Scripts that change the graphic's colour (Unity code writing Image.color) must go through
    /// <see cref="SetImageColor"/>: a direct SelfModulate write is overwritten on the next state change.
    /// </summary>
    [GlobalClass]
    public partial class ButtonColorTint : Node
    {
        [Export] public BaseButton Button { get; set; }
        [Export] public CanvasItem Target { get; set; }

        [Export]
        public Color ImageColor
        {
            get => _imageColor;
            set
            {
                if (_imageColor == value) return;
                _imageColor = value;
                // Unity applies Image.color at once; only the state colour fades.
                if (_ready) Snap();
            }
        }

        [Export] public Color NormalColor { get; set; } = Colors.White;
        [Export] public Color HighlightedColor { get; set; } = new(0.9607843f, 0.9607843f, 0.9607843f);
        [Export] public Color PressedColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f);
        [Export] public Color DisabledColor { get; set; } = new(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);
        [Export] public float FadeDuration { get; set; } = 0.1f;

        private Color _imageColor = Colors.White;
        private bool _ready;
        private Tween _fade;
        private Color _shown;

        /// <summary>
        /// Sets <paramref name="target"/>'s own colour (Unity's <c>Image.color = c</c>). When a tint
        /// sibling of the target drives it, the colour becomes that tint's <see cref="ImageColor"/>
        /// and keeps being multiplied by the button state; otherwise it is written to SelfModulate.
        /// </summary>
        public static void SetImageColor(CanvasItem target, Color color)
        {
            if (target == null || !IsInstanceValid(target)) return;
            var tint = FindFor(target);
            if (tint != null) tint.ImageColor = color;
            else target.SelfModulate = color;
        }

        /// <summary>The tint whose <see cref="Target"/> is <paramref name="target"/>, looked up
        /// among the target's siblings and their children (a tint lives under the Button, next to its graphic).</summary>
        public static ButtonColorTint FindFor(CanvasItem target)
        {
            if (target == null || !IsInstanceValid(target)) return null;
            Node parent = target.GetParent();
            if (parent == null) return null;
            foreach (Node sibling in NodeChildren.Of(parent))
            {
                if (sibling is ButtonColorTint t && t.Target == target) return t;
                foreach (Node child in NodeChildren.Of(sibling))
                    if (child is ButtonColorTint c && c.Target == target) return c;
            }
            return null;
        }

        public override void _EnterTree()
        {
            Button ??= GetParent() as BaseButton;
            // A Button redraws whenever its draw mode (hover, pressed, disabled) changes.
            if (Button != null) Button.Draw += OnButtonDraw;
            // A button hidden (or under a hidden layer) does not draw, so a state set meanwhile
            // (e.g. disabled) would show stale until the next change: catch up when it shows.
            if (Button != null) Button.VisibilityChanged += OnButtonVisibilityChanged;
        }

        public override void _ExitTree()
        {
            if (Button != null && IsInstanceValid(Button))
            {
                Button.Draw -= OnButtonDraw;
                Button.VisibilityChanged -= OnButtonVisibilityChanged;
            }
            _fade?.Kill();
            _fade = null;
        }

        public override void _Ready()
        {
            _ready = true;
            Snap();
        }

        private void Snap()
        {
            _fade?.Kill();
            _fade = null;
            _shown = _imageColor * StateColor();
            if (Target != null && IsInstanceValid(Target)) Target.SelfModulate = _shown;
        }

        private void OnButtonVisibilityChanged()
        {
            if (_ready && Button.IsVisibleInTree()) Snap();
        }

        private void OnButtonDraw()
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            Color next = _imageColor * StateColor();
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
            if (Button == null || !IsInstanceValid(Button)) return NormalColor;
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
