using System.Collections.Generic;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Generic drop zone used for both the answer strip and the word bank.
    /// Accepts <see cref="WordTile"/> nodes dragged onto it, including drops on
    /// its tiles, which pass the drop up because their mouse filter is Pass.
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

        // Unity compared against each child's pivot, the centre of the tile.
        private int GetInsertIndex(Vector2 globalPos)
        {
            int count = GetChildCount();
            for (int i = 0; i < count; i++)
            {
                // The global rect carries the decoder's fit scale; Size alone does not.
                if (GetChild(i) is Control c && globalPos.X < c.GetGlobalRect().GetCenter().X)
                    return i;
            }
            return count;
        }
    }
}
