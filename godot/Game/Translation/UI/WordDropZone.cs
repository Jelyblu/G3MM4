using System.Collections.Generic;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Generic drop zone used for the word bank (and Reconstruction's answer line).
    /// Accepts <see cref="WordTile"/> nodes dragged onto it, including drops on
    /// its tiles, which pass the drop up because their mouse filter is Pass.
    /// Taps (<see cref="WordTile.Tapped"/>) are handled by the board that spawned the tiles.
    /// </summary>
    [GlobalClass]
    public partial class WordDropZone : WordGridContainer
    {
        public override bool _CanDropData(Vector2 atPosition, Variant data) =>
            data.VariantType == Variant.Type.Object && data.AsGodotObject() is WordTile;

        public override void _DropData(Vector2 atPosition, Variant data)
        {
            if (data.AsGodotObject() is not WordTile tile || !IsInstanceValid(tile)) return;
            tile.DetachForDrop();
            int idx = GetInsertIndex(GetGlobalMousePosition());
            tile.AcceptDrop(this, idx);
        }

        public List<string> GetOrderedWords()
        {
            var words = new List<string>();
            foreach (var tile in GetTiles()) words.Add(tile.Word);
            return words;
        }

        public List<WordTile> GetTiles()
        {
            var tiles = new List<WordTile>();
            foreach (Node child in NodeChildren.Of(this))
                if (child is WordTile tile) tiles.Add(tile);
            return tiles;
        }

        public void Clear()
        {
            foreach (Node child in NodeChildren.Of(this))
            {
                RemoveChild(child);
                child.QueueFree();
            }
        }

        // The tile before which the pointer falls, reading the grid row by row: a drop on the second
        // row used to compare only X against every tile and landed in the first row.
        private int GetInsertIndex(Vector2 globalPos)
        {
            int count = GetChildCount();
            for (int i = 0; i < count; i++)
            {
                // The global rect carries the decoder's fit scale; Size alone does not.
                if (GetChild(i) is not Control c || !c.Visible) continue;
                Rect2 rect = c.GetGlobalRect();
                if (globalPos.Y < rect.Position.Y) return i;
                if (globalPos.Y <= rect.End.Y && globalPos.X < rect.GetCenter().X) return i;
            }
            return count;
        }
    }
}
