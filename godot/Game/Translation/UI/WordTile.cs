using System;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Draggable word tile for the Translation and Reconstruction minigames.
    /// Uses Godot's built-in drag and drop: the tile hides from its zone while
    /// dragged (Unity lifted it to the canvas root) and comes back if the drop
    /// misses, like Unity's ReturnToSaved. The root ColorRect is the border.
    /// A press and release without a drag is a tap (<see cref="Tapped"/>): the board that
    /// spawned the tile decides where it goes, so touch players never need a precise drag.
    /// </summary>
    [GlobalClass]
    public partial class WordTile : ColorRect
    {
        private const float DragAlpha = 0.75f;
        private const int MaxFontSize = 25;
        private const int MinFontSize = 10;

        /// <summary>Group of the drag preview holder, so world-text scans skip the floating copy.</summary>
        public const string DragPreviewGroup = "word_tile_drag_preview";

        /// <summary>Raised (deferred, so it may move the tile) when the tile is pressed and released without a drag.</summary>
        public event Action<WordTile> Tapped;

        [Export] public StringName TapAction { get; set; } = "pointer_press";

        [ExportGroup("UI References")]
        [Export] public ColorRect Bg { get; set; }
        [Export] public Label WordLabel { get; set; }

        [ExportGroup("Colors")]
        [Export] public Color NormalBg { get; set; } = new(0.08f, 0.10f, 0.18f, 1f);
        [Export] public Color HoverBg { get; set; } = new(0.12f, 0.16f, 0.28f, 1f);
        [Export] public Color BorderCyan { get; set; } = new(0f, 1f, 0.96f, 0.6f);
        [Export] public Color CorrectColor { get; set; } = new(0.1f, 0.85f, 0.45f, 1f);
        [Export] public Color WrongColor { get; set; } = new(1f, 0.2f, 0.3f, 1f);

        public string Word => WordLabel != null ? WordLabel.Text : "";

        /// <summary>Fixed in place after a check: no drag, no tap, no hover.</summary>
        public bool IsLocked => _locked;

        private bool _locked;
        private bool _dragging;
        private bool _pressed;
        private bool _flagged;

        public override void _EnterTree()
        {
            MouseEntered += OnPointerEnter;
            MouseExited += OnPointerExit;
            Resized += FitFont;
        }

        public override void _ExitTree()
        {
            MouseEntered -= OnPointerEnter;
            MouseExited -= OnPointerExit;
            Resized -= FitFont;
        }

        /// <summary>Initializes the tile with a word.</summary>
        public void Setup(string word)
        {
            if (WordLabel != null) WordLabel.Text = word;
            ResetVisual();
            FitFont();
        }

        // ── Drag and drop ───────────────────────────────────────────────

        public override Variant _GetDragData(Vector2 atPosition)
        {
            if (_locked) return default;

            // Flags 0: a plain copy of the visuals, without this script.
            var preview = (Control)Duplicate(0);
            preview.Modulate = new Color(1, 1, 1, DragAlpha);
            preview.Size = Size;
            // Match the tile as drawn: the decoder may shrink its board to fit a long signal.
            Vector2 scale = GetGlobalTransform().Scale;
            preview.Scale = scale;
            preview.Position = -atPosition * scale;
            var holder = new Control();
            holder.AddToGroup(DragPreviewGroup);
            holder.AddChild(preview);
            SetDragPreview(holder);

            _dragging = true;
            _pressed = false;
            Visible = false;
            return this;
        }

        public override void _GuiInput(InputEvent e)
        {
            if (_locked || !e.IsAction(TapAction)) return;
            if (e.IsPressed()) { _pressed = true; return; }
            if (!_pressed || _dragging) return;
            _pressed = false;
            AcceptEvent();
            Callable.From(() => { if (IsInstanceValid(this) && !_locked) Tapped?.Invoke(this); }).CallDeferred();
        }

        public override void _Notification(int what)
        {
            if (what != NotificationDragEnd || !_dragging) return;
            _dragging = false;
            // A drop on a zone already re-parented and showed the tile; anything else returns it home.
            if (!Visible) ReturnToSaved();
        }

        private void OnPointerEnter()
        {
            if (Bg != null && !_locked && !_flagged) Bg.Color = HoverBg;
        }

        private void OnPointerExit()
        {
            _pressed = false;
            if (Bg != null && !_locked && !_flagged) Bg.Color = NormalBg;
        }

        // ── Public helpers ─────────────────────────────────────────────

        /// <summary>Takes the tile out of its zone so the drop index is computed without it.</summary>
        public void DetachForDrop() => GetParent()?.RemoveChild(this);

        public void AcceptDrop(Node newParent, int siblingIndex = -1)
        {
            if (GetParent() != newParent)
            {
                GetParent()?.RemoveChild(this);
                newParent.AddChild(this);
            }
            if (siblingIndex >= 0) newParent.MoveChild(this, Mathf.Min(siblingIndex, newParent.GetChildCount() - 1));
            Visible = true;
            Modulate = Colors.White;
            // A moved tile is a new guess: drop the red flag of the last check, and the hover fill
            // (a tap moves it away from under the pointer without a MouseExited).
            if (!_locked) ResetVisual();
        }

        public void ReturnToSaved()
        {
            Visible = true;
            Modulate = Colors.White;
        }

        /// <summary>Paints the verdict and locks the tile (no drags, no hover, drops fall through to the zone).</summary>
        public void ShowResult(bool correct) => ShowVerdict(correct, true);

        /// <summary>
        /// Paints the verdict; a tile left unlocked keeps its red flag until it is moved, so the
        /// player can fix it in place.
        /// </summary>
        public void ShowVerdict(bool correct, bool lockTile)
        {
            Color = correct ? CorrectColor : WrongColor;
            // A 2 px border alone is easy to miss on a full board; the fill carries the verdict too.
            if (Bg != null) Bg.Color = NormalBg.Lerp(Color, 0.3f);
            _flagged = !lockTile;
            _locked = lockTile;
            _pressed = false;
            MouseFilter = lockTile ? MouseFilterEnum.Ignore : MouseFilterEnum.Pass;
        }

        public void ResetVisual()
        {
            Color = BorderCyan;
            if (Bg != null) Bg.Color = NormalBg;
            _locked = false;
            _flagged = false;
            MouseFilter = MouseFilterEnum.Pass;
        }

        // TMP auto-size (10–25.3 pt): the largest size whose line fits the label's authored
        // rect. The label's own size can't be used: a Label grows to fit its font.
        private void FitFont()
        {
            if (WordLabel == null) return;
            Font font = WordLabel.GetThemeFont("font");
            Vector2 box = Size - Inset(WordLabel) - (Bg != null ? Inset(Bg) : Vector2.Zero);
            int size = MaxFontSize;
            while (size > MinFontSize &&
                   (font.GetStringSize(Word, HorizontalAlignment.Left, -1, size).X > box.X || font.GetHeight(size) > box.Y))
                size--;
            WordLabel.AddThemeFontSizeOverride("font_size", size);
        }

        private static Vector2 Inset(Control c) =>
            new(c.OffsetLeft - c.OffsetRight, c.OffsetTop - c.OffsetBottom);
    }
}
