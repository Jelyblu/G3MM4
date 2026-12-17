using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Unity's GridLayoutGroup (flexible columns, horizontal start axis) plus the
    /// ContentSizeFitter and LayoutElement the word zones carried: every visible
    /// child gets the same cell, the block is placed by <see cref="ChildAlignment"/>,
    /// and with <see cref="FitHeight"/> the zone grows to its rows (never below
    /// <see cref="MinHeight"/>) in the direction set by grow_vertical, like Unity's pivot.
    /// </summary>
    [GlobalClass, Tool]
    public partial class WordGridContainer : Container
    {
        /// <summary>Unity's TextAnchor order: Upper/Middle/Lower × Left/Center/Right.</summary>
        public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }

        private Vector2 _cellSize = new(150, 50);
        private Vector2 _spacing = new(10, 10);
        private Vector4I _padding;
        private TextAnchor _childAlignment = TextAnchor.MiddleCenter;
        private float _minHeight;
        private bool _fitHeight = true;
        private StyleBox _background;

        [Export] public Vector2 CellSize { get => _cellSize; set { _cellSize = value; Relayout(); } }
        [Export] public Vector2 Spacing { get => _spacing; set { _spacing = value; Relayout(); } }
        /// <summary>Left, right, top, bottom, as in Unity's RectOffset.</summary>
        [Export] public Vector4I Padding { get => _padding; set { _padding = value; Relayout(); } }
        [Export] public TextAnchor ChildAlignment { get => _childAlignment; set { _childAlignment = value; Relayout(); } }
        [Export] public float MinHeight { get => _minHeight; set { _minHeight = value; Relayout(); } }
        /// <summary>ContentSizeFitter vertical = PreferredSize.</summary>
        [Export] public bool FitHeight { get => _fitHeight; set { _fitHeight = value; Relayout(); } }
        /// <summary>The zone's Image colour (and Outline, when it had one).</summary>
        [Export] public StyleBox Background { get => _background; set { _background = value; QueueRedraw(); } }

        public override void _Notification(int what)
        {
            if (what == NotificationSortChildren) PlaceChildren();
            else if (what == NotificationResized) UpdateMinimumSize();
            else if (what == NotificationDraw && _background != null) DrawStyleBox(_background, new Rect2(Vector2.Zero, Size));
        }

        public override Vector2 _GetMinimumSize() => new(0, HeightFor(Size.X, CountCells()));

        /// <summary>
        /// The height this zone needs at <paramref name="width"/>, counting hidden children too
        /// (a tile hides while dragged), so a layout fitted with it does not jump mid-drag.
        /// </summary>
        public float HeightForWidth(float width)
        {
            int count = 0;
            foreach (Node child in NodeChildren.Of(this))
                if (child is Control c && !c.TopLevel) count++;
            return HeightFor(width, count);
        }

        private float HeightFor(float width, int count)
        {
            if (!_fitHeight) return _minHeight;
            int rows = Mathf.CeilToInt(count / (float)ColumnsFor(width) - 0.001f);
            float preferred = _padding.Z + _padding.W + _cellSize.Y * rows + _spacing.Y * (rows - 1);
            return Mathf.Max(_minHeight, preferred);
        }

        private void Relayout()
        {
            UpdateMinimumSize();
            QueueSort();
            QueueRedraw();
        }

        private int ColumnsFor(float width) =>
            Mathf.Max(1, Mathf.FloorToInt((width - _padding.X - _padding.Y + _spacing.X + 0.001f) / (_cellSize.X + _spacing.X)));

        private int RowsFor(float height) =>
            Mathf.Max(1, Mathf.FloorToInt((height - _padding.Z - _padding.W + _spacing.Y + 0.001f) / (_cellSize.Y + _spacing.Y)));

        private int CountCells()
        {
            int count = 0;
            foreach (Node child in NodeChildren.Of(this))
                if (child is Control c && c.Visible && !c.TopLevel) count++;
            return count;
        }

        private void PlaceChildren()
        {
            int count = CountCells();
            if (count == 0) return;

            int columns = ColumnsFor(Size.X);
            int usedColumns = Mathf.Clamp(columns, 1, count);
            // Like GridLayoutGroup, align by the rows that fit the rect, not all rows: a fixed-height
            // zone with more rows than room lets the extra ones overflow below instead of re-centring.
            int usedRows = Mathf.Clamp(RowsFor(Size.Y), 1, Mathf.CeilToInt(count / (float)columns));
            var required = new Vector2(
                usedColumns * _cellSize.X + (usedColumns - 1) * _spacing.X,
                usedRows * _cellSize.Y + (usedRows - 1) * _spacing.Y);
            var start = new Vector2(
                _padding.X + (Size.X - _padding.X - _padding.Y - required.X) * ((int)_childAlignment % 3) * 0.5f,
                _padding.Z + (Size.Y - _padding.Z - _padding.W - required.Y) * ((int)_childAlignment / 3) * 0.5f);

            int i = 0;
            foreach (Node child in NodeChildren.Of(this))
            {
                if (child is not Control c || !c.Visible || c.TopLevel) continue;
                var cell = new Vector2(i % columns, i / columns);
                FitChildInRect(c, new Rect2(start + cell * (_cellSize + _spacing), _cellSize));
                i++;
            }
        }
    }
}
