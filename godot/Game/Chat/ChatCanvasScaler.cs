using Godot;

namespace G3MM4.Game.Chat
{
    /// <summary>
    /// Stands in for Unity's CanvasScaler (Scale With Screen Size, 1080x1920 reference, match
    /// width) on the chat canvas: scales this Control so the visible width is
    /// <see cref="ReferenceWidth"/> design units, and sizes it to fill the screen at that scale.
    /// The chat's font and bar sizes are Unity's numbers in those units.
    /// </summary>
    public partial class ChatCanvasScaler : Control
    {
        [Export] public float ReferenceWidth { get; set; } = 1080f;

        public override void _EnterTree() => GetViewport().SizeChanged += Fit;

        public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

        public override void _Ready() => Fit();

        private void Fit()
        {
            Rect2 visible = GetViewportRect();
            if (visible.Size.X <= 0f || ReferenceWidth <= 0f) return;
            float scale = visible.Size.X / ReferenceWidth;
            Scale = new Vector2(scale, scale);
            Position = visible.Position;
            Size = visible.Size / scale;
        }
    }
}
