using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Unity's CanvasScaler in "Scale With Screen Size" mode for a canvas designed at a smaller
    /// reference than the game's 1920x1080 (Room 404's 1280x720). The Control fills the visible
    /// screen in design units: scale = exp(lerp(ln(W / refW), ln(H / refH), Match)), as uGUI's
    /// "match width or height". A fixed 1280x720 Control at scale 1.5 only matches at 16:9.
    /// </summary>
    [GlobalClass]
    public partial class ReferenceCanvasScaler : Control
    {
        [Export] public Vector2 ReferenceResolution { get; set; } = new Vector2(1280f, 720f);
        /// <summary>0 = match width, 1 = match height, 0.5 = Unity's default blend.</summary>
        [Export(PropertyHint.Range, "0,1,0.01")] public float Match { get; set; } = 0.5f;

        public override void _EnterTree() => GetViewport().SizeChanged += Fit;

        public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

        public override void _Ready() => Fit();

        private void Fit()
        {
            Rect2 visible = GetViewportRect();
            if (visible.Size.X <= 0f || visible.Size.Y <= 0f) return;
            if (ReferenceResolution.X <= 0f || ReferenceResolution.Y <= 0f) return;
            float logW = Mathf.Log(visible.Size.X / ReferenceResolution.X);
            float logH = Mathf.Log(visible.Size.Y / ReferenceResolution.Y);
            float scale = Mathf.Exp(Mathf.Lerp(logW, logH, Match));
            Scale = new Vector2(scale, scale);
            Position = visible.Position;
            Size = visible.Size / scale;
        }
    }
}
