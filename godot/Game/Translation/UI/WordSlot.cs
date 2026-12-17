using System;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// One position of the decoder's answer: holds at most one <see cref="WordTile"/>, sized to
    /// the slot. Drops are reported, not handled, because a swap needs the tile's origin and the
    /// bank, which the board owns (<see cref="TranslationPuzzleBoard"/>). A locked slot
    /// holds a word confirmed by a check and refuses drops.
    /// </summary>
    [GlobalClass]
    public partial class WordSlot : Container
    {
        /// <summary>The empty slot's frame; a tile covers it.</summary>
        [Export] public StyleBox Background { get; set; }

        public event Action<WordSlot, WordTile> TileDropped;

        public bool Locked { get; set; }

        public WordTile Tile
        {
            get
            {
                foreach (Node child in NodeChildren.Of(this))
                    if (child is WordTile tile && !tile.IsQueuedForDeletion()) return tile;
                return null;
            }
        }

        /// <summary>The word in the slot, or empty. A tile being dragged out still counts until it lands.</summary>
        public string Word => Tile?.Word ?? "";

        public override bool _CanDropData(Vector2 atPosition, Variant data) =>
            !Locked && data.VariantType == Variant.Type.Object && data.AsGodotObject() is WordTile;

        public override void _DropData(Vector2 atPosition, Variant data)
        {
            if (data.AsGodotObject() is not WordTile tile || !IsInstanceValid(tile)) return;
            TileDropped?.Invoke(this, tile);
        }

        public override void _Notification(int what)
        {
            if (what == NotificationSortChildren)
            {
                foreach (Node child in NodeChildren.Of(this))
                    if (child is Control c) FitChildInRect(c, new Rect2(Vector2.Zero, Size));
            }
            else if (what == NotificationDraw && Background != null)
            {
                DrawStyleBox(Background, new Rect2(Vector2.Zero, Size));
            }
        }
    }
}
