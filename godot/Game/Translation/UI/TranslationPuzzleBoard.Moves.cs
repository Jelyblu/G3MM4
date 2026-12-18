using System.Collections.Generic;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// How tiles move on the decoder's board (the rules are Core's <see cref="TranslationBoardRules"/>).
    /// A drop on a slot swaps with its tile (which goes where the dropped one came from: another slot
    /// or the bank); a tap on a placed tile sends it back to the bank and a tap on a bank tile fills
    /// the first free slot, so nothing needs a precise drag on a phone. The hint locks the right slots,
    /// flags the wrong tiles, and may put one more right word in place.
    /// </summary>
    public sealed partial class TranslationPuzzleBoard
    {
        /// <summary>Off while no round is being solved: a tap or a drop then does nothing.</summary>
        public bool Interactive { get; set; }

        /// <summary>True when every slot holds its right word (a reveal may finish the board).</summary>
        public bool IsSolved(IReadOnlyList<string> correct) => TranslationAnswerCheck.IsAnswerCorrect(AnswerWords(), correct);

        /// <summary>
        /// After a wrong DECODE with attempts left: right slots lock in green, wrong tiles turn red
        /// but stay movable, and the slot the check chose gets its word from the bank or another
        /// slot; the tile it held goes to the bank, so the hole shows where the player has to look.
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

        /// <summary>
        /// Before the player starts: puts the right word in each given slot and locks it, as the hint
        /// does, so the easier the round the more of the answer is already in place.
        /// </summary>
        public void Prefill(IReadOnlyList<int> slots, IReadOnlyList<string> correct)
        {
            foreach (int i in slots)
                if (i >= 0 && i < _slots.Count && i < correct.Count) Reveal(_slots[i], correct[i]);
        }

        private void Reveal(WordSlot slot, string word)
        {
            var bank = _bankZone?.GetTiles() ?? new List<WordTile>();
            var (source, index) = TranslationBoardRules.RevealSource(word, Words(bank), AnswerWords(), Locks());
            WordTile tile = source == TranslationBoardRules.Source.Bank ? bank[index]
                : source == TranslationBoardRules.Source.Slot ? _slots[index].Tile : null;
            if (tile == null) return;
            if (slot.Tile is WordTile occupant && occupant != tile && _bankZone != null) occupant.AcceptDrop(_bankZone);
            tile.DetachForDrop();
            tile.AcceptDrop(slot);
            slot.Locked = true;
            tile.ShowVerdict(true, true);
        }

        private void OnTileDropped(WordSlot slot, WordTile tile)
        {
            if (!Interactive || slot.Locked) { tile.ReturnToSaved(); return; }
            Node from = tile.GetParent();
            if (from == slot) { tile.ReturnToSaved(); return; }
            WordTile occupant = slot.Tile;
            int fromSlot = from is WordSlot s ? _slots.IndexOf(s) : -1;
            tile.DetachForDrop();
            if (occupant != null && occupant != tile)
            {
                int to = TranslationBoardRules.DisplacedTo(fromSlot, Locks());
                if (to >= 0) occupant.AcceptDrop(_slots[to]);
                else if (_bankZone != null) occupant.AcceptDrop(_bankZone);
            }
            tile.AcceptDrop(slot);
        }

        // A placed tile goes back to the bank; a bank tile fills the first free slot, if there is one.
        private void OnTileTapped(WordTile tile)
        {
            if (!Interactive || !GodotObject.IsInstanceValid(tile)) return;
            if (tile.GetParent() is WordSlot placed)
            {
                if (!placed.Locked && _bankZone != null) tile.AcceptDrop(_bankZone);
                return;
            }
            int free = TranslationBoardRules.FirstFreeSlot(AnswerWords(), Locks());
            if (free >= 0) tile.AcceptDrop(_slots[free]);
        }

        private List<bool> Locks()
        {
            var locks = new List<bool>();
            foreach (var slot in _slots) locks.Add(slot.Locked);
            return locks;
        }

        private static List<string> Words(List<WordTile> tiles)
        {
            var words = new List<string>();
            foreach (var t in tiles) words.Add(t.Word);
            return words;
        }
    }
}
