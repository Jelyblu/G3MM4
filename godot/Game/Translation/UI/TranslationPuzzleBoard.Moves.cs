using System;
using System.Collections.Generic;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// How tiles move on the decoder's board. A drop on a slot swaps with its tile (which goes
    /// where the dropped one came from: another slot or the bank); a tap on a placed tile sends it
    /// back to the bank and a tap on a bank tile fills the first free slot, so nothing needs a
    /// precise drag on a phone. The hint locks the right slots, flags the wrong tiles, and may
    /// put one more right word in place.
    /// </summary>
    public sealed partial class TranslationPuzzleBoard
    {
        /// <summary>Off while no round is being solved: a tap or a drop then does nothing.</summary>
        public bool Interactive { get; set; }

        // A placed tile goes back to the bank; a bank tile fills the first free slot, if there is one.
        private void OnTileTapped(WordTile tile)
        {
            if (!Interactive || !GodotObject.IsInstanceValid(tile)) return;
            if (tile.GetParent() is WordSlot placed)
            {
                if (!placed.Locked && _bankZone != null) tile.AcceptDrop(_bankZone);
                return;
            }
            foreach (var slot in _slots)
            {
                if (slot.Locked || slot.Tile != null) continue;
                tile.AcceptDrop(slot);
                return;
            }
        }

        /// <summary>
        /// After a wrong DECODE with attempts left: right slots lock in green, wrong tiles turn red
        /// but stay movable, and the slot the check chose gets its word from the bank or another slot.
        /// </summary>
        public void ApplyHint(TranslationDecoderCheck check, IReadOnlyList<string> correct)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                bool right = i < check.Matches.Length && check.Matches[i];
                if (right) _slots[i].Locked = true;
                _slots[i].Tile?.ShowVerdict(right, right);
            }
            if (check.RevealIndex >= 0 && check.RevealIndex < _slots.Count && check.RevealIndex < correct.Count)
                Reveal(_slots[check.RevealIndex], correct[check.RevealIndex]);
        }

        private void Reveal(WordSlot slot, string word)
        {
            WordTile tile = FindLoose(word);
            if (tile == null) return;
            Move(tile, slot);
            slot.Locked = true;
            tile.ShowVerdict(true, true);
        }

        // A tile with the word that is not fixed yet: from the bank first, so the board changes least.
        private WordTile FindLoose(string word)
        {
            if (_bankZone != null)
                foreach (var tile in _bankZone.GetTiles())
                    if (Same(tile.Word, word)) return tile;
            foreach (var slot in _slots)
                if (!slot.Locked && slot.Tile is WordTile t && Same(t.Word, word)) return t;
            return null;
        }

        private void OnTileDropped(WordSlot slot, WordTile tile)
        {
            if (!Interactive || slot.Locked) { tile.ReturnToSaved(); return; }
            Move(tile, slot);
        }

        // Puts the tile in the slot; the slot's tile goes where the moved one came from.
        private void Move(WordTile tile, WordSlot slot)
        {
            Node from = tile.GetParent();
            if (from == slot) { tile.ReturnToSaved(); return; }
            WordTile occupant = slot.Tile;
            tile.DetachForDrop();
            if (occupant != null && occupant != tile)
            {
                if (from is WordSlot fromSlot && !fromSlot.Locked) occupant.AcceptDrop(fromSlot);
                else if (_bankZone != null) occupant.AcceptDrop(_bankZone);
            }
            tile.AcceptDrop(slot);
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
