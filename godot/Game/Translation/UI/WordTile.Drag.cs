using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Dragging and tapping a tile. A tap is a press and release without a drag, or a drag that
    /// ended within <see cref="WordTile.TapSlop"/> of where it started and moved nothing: on a phone
    /// a tap jitters, and a micro-drag back onto its own slot did nothing at all. The pointer is
    /// followed from the input events themselves while dragging: GetGlobalMousePosition and the
    /// drop position read the OS pointer, which is (0, 0) for the headless flow tests.
    /// </summary>
    public partial class WordTile
    {
        private Vector2 _pressAt;
        private Vector2? _pointer;

        /// <summary>The pointer while this tile is dragged, in canvas coordinates (as GetGlobalRect); null otherwise.</summary>
        public Vector2? DragPointer => _dragging && _pointer is Vector2 p && IsInsideTree()
            ? GetGlobalTransform() * (GetGlobalTransformWithCanvas().AffineInverse() * p)
            : null;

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
            _dragOrigin = GetParent();
            _pointer = null;
            Visible = false;
            return this;
        }

        public override void _GuiInput(InputEvent e)
        {
            if (_locked || !e.IsAction(TapAction)) return;
            if (e.IsPressed())
            {
                _pressed = true;
                if (e is InputEventMouse m) _pressAt = GetGlobalTransformWithCanvas() * m.Position;
                return;
            }
            if (!_pressed || _dragging) return;
            _pressed = false;
            AcceptEvent();
            RaiseTap();
        }

        // Viewport coordinates, like _pressAt.
        public override void _Input(InputEvent e)
        {
            if (_dragging && e is InputEventMouse m) _pointer = m.Position;
        }

        public override void _Notification(int what)
        {
            if (what != NotificationDragEnd || !_dragging) return;
            _dragging = false;
            // A drop on a zone already re-parented and showed the tile; anything else returns it home.
            if (!Visible) ReturnToSaved();
            bool stayed = GetParent() == _dragOrigin;
            _dragOrigin = null;
            if (_pressed && stayed && _pointer is Vector2 at && at.DistanceTo(_pressAt) <= TapSlop) RaiseTap();
            _pressed = false;
            _pointer = null;
        }

        private void RaiseTap() =>
            Callable.From(() => { if (IsInstanceValid(this) && !_locked) Tapped?.Invoke(this); }).CallDeferred();
    }
}
