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
            // The tile follows the pointer from the input events; the drop position reads the OS
            // pointer, which is (0, 0) headless, so the flow tests never exercised the insert index.
            Vector2 at = tile.DragPointer ?? GetGlobalTransform() * atPosition;
            tile.DetachForDrop();
            int idx = GetInsertIndex(at);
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

        // The row nearest the pointer (its band, or the first/last row when the pointer is above or
        // below them), then by X inside that row. Comparing X against every tile put a drop on the
        // second row into the first. The global rect carries the decoder's fit scale; Size alone does not.
        private int GetInsertIndex(Vector2 globalPos)
        {
            float bestDistance = float.MaxValue, rowTop = 0f;
            foreach (Node child in NodeChildren.Of(this))
            {
                if (child is not Control c || !c.Visible) continue;
                Rect2 r = c.GetGlobalRect();
                float d = globalPos.Y < r.Position.Y ? r.Position.Y - globalPos.Y : Mathf.Max(0f, globalPos.Y - r.End.Y);
                if (d < bestDistance - 0.5f) { bestDistance = d; rowTop = r.Position.Y; }
            }
            if (bestDistance == float.MaxValue) return GetChildCount();

            int afterRow = -1;
            for (int i = 0; i < GetChildCount(); i++)
            {
                if (GetChild(i) is not Control c || !c.Visible) continue;
                Rect2 r = c.GetGlobalRect();
                if (Mathf.Abs(r.Position.Y - rowTop) > 0.5f) continue;
                if (globalPos.X < r.GetCenter().X) return i;
                afterRow = i + 1;
            }
            return afterRow >= 0 ? afterRow : GetChildCount();
        }
    }
}
