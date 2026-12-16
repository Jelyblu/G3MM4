using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Unity's sliced (9-slice) Image: a sprite region drawn with fixed corners and stretched
    /// edges, with the corners scaled by 1 / <see cref="PixelsPerUnitMultiplier"/> and shrunk when
    /// they would not fit, as Unity does. Godot's StyleBoxTexture and NinePatchRect cannot scale
    /// their corners, and the game's frame sheets have ~100 px ornaments drawn at a fraction of that.
    /// Tint with <c>SelfModulate</c> (Unity's Image.color).
    /// </summary>
    [Tool]
    [GlobalClass]
    public partial class SlicedImage : Control
    {
        private Texture2D _texture;
        private Rect2 _region;
        private Vector4I _border;
        private float _multiplier = 1f;
        private bool _fillCenter = true;
        private bool _preserveAspect;

        [Export] public Texture2D Texture { get => _texture; set { _texture = value; QueueRedraw(); } }
        /// <summary>Sprite rect in texture pixels, top-left origin. Empty = the whole texture.</summary>
        [Export] public Rect2 Region { get => _region; set { _region = value; QueueRedraw(); } }
        /// <summary>Sprite border in texture pixels: left, top, right, bottom.</summary>
        [Export] public Vector4I Border { get => _border; set { _border = value; QueueRedraw(); } }
        [Export(PropertyHint.Range, "0.01,20,0.01,or_greater")]
        public float PixelsPerUnitMultiplier { get => _multiplier; set { _multiplier = Mathf.Max(0.01f, value); QueueRedraw(); } }
        [Export] public bool FillCenter { get => _fillCenter; set { _fillCenter = value; QueueRedraw(); } }
        /// <summary>
        /// Unity's <c>Image.preserveAspect</c> on a simple (unsliced) image: the region keeps its
        /// ratio and is fitted inside the rect, centred. Ignored while <see cref="Border"/> is set.
        /// </summary>
        [Export] public bool PreserveAspect { get => _preserveAspect; set { _preserveAspect = value; QueueRedraw(); } }

        public override void _Notification(int what)
        {
            if (what == NotificationResized) QueueRedraw();
        }

        public override void _Draw()
        {
            if (_texture == null) return;
            Rect2 src = _region.HasArea() ? _region : new Rect2(Vector2.Zero, _texture.GetSize());
            if (_preserveAspect && _border == Vector4I.Zero)
            {
                DrawTextureRectRegion(_texture, FitInside(src.Size, Size), src);
                return;
            }

            // Border in texture px → canvas px, then shrunk per axis when the rect is too small.
            float l = _border.X / _multiplier, t = _border.Y / _multiplier;
            float r = _border.Z / _multiplier, b = _border.W / _multiplier;
            Vector2 size = Size;
            if (l + r > size.X && l + r > 0f) { float k = size.X / (l + r); l *= k; r *= k; }
            if (t + b > size.Y && t + b > 0f) { float k = size.Y / (t + b); t *= k; b *= k; }

            float[] dx = { 0f, l, size.X - r, size.X };
            float[] dy = { 0f, t, size.Y - b, size.Y };
            float[] sx = { src.Position.X, src.Position.X + _border.X, src.End.X - _border.Z, src.End.X };
            float[] sy = { src.Position.Y, src.Position.Y + _border.Y, src.End.Y - _border.W, src.End.Y };

            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                if (row == 1 && col == 1 && !_fillCenter) continue;
                var dest = new Rect2(dx[col], dy[row], dx[col + 1] - dx[col], dy[row + 1] - dy[row]);
                var part = new Rect2(sx[col], sy[row], sx[col + 1] - sx[col], sy[row + 1] - sy[row]);
                if (dest.Size.X <= 0f || dest.Size.Y <= 0f || part.Size.X <= 0f || part.Size.Y <= 0f) continue;
                DrawTextureRectRegion(_texture, dest, part);
            }
        }

        private static Rect2 FitInside(Vector2 source, Vector2 rect)
        {
            if (source.X <= 0f || source.Y <= 0f) return new Rect2(Vector2.Zero, rect);
            float scale = Mathf.Min(rect.X / source.X, rect.Y / source.Y);
            Vector2 drawn = source * scale;
            return new Rect2((rect - drawn) * 0.5f, drawn);
        }
    }
}
