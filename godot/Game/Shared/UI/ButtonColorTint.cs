using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// uGUI's ColorTint transition for a button drawn by a sprite child: the
    /// target's colour is the Image colour times the current state's tint.
    /// Godot styles a flat button per state, but a 9-sliced sprite (see
    /// <see cref="SlicedImage"/>) needs its modulate driven instead.
    /// Child of the button it follows.
    /// </summary>
    [GlobalClass]
    public partial class ButtonColorTint : Node
    {
        [Export] public CanvasItem Target { get; set; }
        /// <summary>Unity's Image.color.</summary>
        [Export] public Color ImageColor { get; set; } = Colors.White;
        [Export] public Color NormalTint { get; set; } = Colors.White;
        [Export] public Color HoverTint { get; set; } = new Color(0.9607843f, 0.9607843f, 0.9607843f, 1f);
        [Export] public Color PressedTint { get; set; } = new Color(0.78431374f, 0.78431374f, 0.78431374f, 1f);
        [Export] public Color DisabledTint { get; set; } = new Color(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);

        private BaseButton _button;

        public override void _Ready()
        {
            _button = GetParent() as BaseButton;
            Apply();
        }

        public override void _Process(double delta) => Apply();

        private void Apply()
        {
            if (Target == null || _button == null) return;
            Color tint = _button.GetDrawMode() switch
            {
                BaseButton.DrawMode.Disabled => DisabledTint,
                BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed => PressedTint,
                BaseButton.DrawMode.Hover => HoverTint,
                _ => NormalTint,
            };
            Target.SelfModulate = ImageColor * tint;
        }
    }
}
