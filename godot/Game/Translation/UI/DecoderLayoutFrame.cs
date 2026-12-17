using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Holds the decoder's content column and shrinks it uniformly when a long signal needs more
    /// rows of slots and tiles than the frame has room for, so the header above and the buttons
    /// below are never covered and every tile stays reachable. Word zones are measured at the width
    /// they would get (<see cref="WordGridContainer.HeightForWidth"/>), since a narrower scale
    /// gives them more columns. Within one puzzle the scale only shrinks, so tiles moving
    /// between zones never make the board jump; <see cref="Refit"/> starts over.
    /// </summary>
    [GlobalClass]
    public partial class DecoderLayoutFrame : Control
    {
        [Export] public BoxContainer Content { get; set; }
        [Export(PropertyHint.Range, "0.2,1,0.01")] public float MinScale { get; set; } = 0.45f;
        [Export] public float ScaleStep { get; set; } = 0.025f;

        private float _scale = 1f;
        private bool _queued;

        public float ContentScale => _scale;

        public override void _EnterTree()
        {
            Resized += Refit;
            if (Content != null) Content.MinimumSizeChanged += QueueShrink;
        }

        public override void _Ready() => Refit();

        public override void _ExitTree()
        {
            Resized -= Refit;
            if (Content != null && IsInstanceValid(Content)) Content.MinimumSizeChanged -= QueueShrink;
        }

        /// <summary>Fits from full size again: call when a new puzzle is put on the board.</summary>
        public void Refit() => Fit(allowGrow: true);

        private void QueueShrink()
        {
            if (_queued) return;
            _queued = true;
            Callable.From(() => { _queued = false; if (IsInstanceValid(this)) Fit(allowGrow: false); }).CallDeferred();
        }

        private void Fit(bool allowGrow)
        {
            if (Content == null || Size.X <= 0f || Size.Y <= 0f) return;
            float scale = allowGrow ? 1f : _scale;
            while (scale > MinScale && NeededHeight(Size.X / scale) * scale > Size.Y + 0.5f)
                scale -= ScaleStep;
            _scale = Mathf.Max(scale, MinScale);
            Content.Position = Vector2.Zero;
            Content.Scale = new Vector2(_scale, _scale);
            Content.Size = Size / _scale;
        }

        private float NeededHeight(float width)
        {
            float total = 0f;
            int shown = 0;
            foreach (Node child in NodeChildren.Of(Content))
            {
                if (child is not Control c || !c.Visible) continue;
                total += HeightOf(c, width);
                shown++;
            }
            return total + Mathf.Max(0, shown - 1) * Content.GetThemeConstant("separation");
        }

        // A zone, or a stack of zones (the answer slots under the answer tiles): the tallest one.
        private static float HeightOf(Control c, float width)
        {
            if (c is WordGridContainer grid) return grid.HeightForWidth(width);
            float height = 0f;
            bool hasGrid = false;
            foreach (Node child in NodeChildren.Of(c))
            {
                if (child is not WordGridContainer g) continue;
                height = Mathf.Max(height, g.HeightForWidth(width));
                hasGrid = true;
            }
            return hasGrid ? height : c.GetCombinedMinimumSize().Y;
        }
    }
}
