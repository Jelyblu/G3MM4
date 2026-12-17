using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    /// <summary>
    /// Where tiles go on the decoder's board, decided on words alone so it is tested without
    /// nodes. Slots are listed in order with their word ("" when empty) and whether a check
    /// locked them; the bank is the list of its tiles' words.
    /// </summary>
    public static class TranslationBoardRules
    {
        public enum Source { None, Bank, Slot }

        /// <summary>The first empty, unlocked slot (where a tapped bank tile goes), or -1.</summary>
        public static int FirstFreeSlot(IReadOnlyList<string> slots, IReadOnlyList<bool> locked)
        {
            for (int i = 0; i < slots.Count; i++)
                if (!IsLocked(locked, i) && string.IsNullOrEmpty(slots[i])) return i;
            return -1;
        }

        /// <summary>
        /// Where a tile dropped on a full slot sends that slot's tile: back to the slot the dropped
        /// tile came from (a swap) when it came from an unlocked slot, else to the bank (-1).
        /// </summary>
        public static int DisplacedTo(int fromSlot, IReadOnlyList<bool> locked) =>
            fromSlot >= 0 && !IsLocked(locked, fromSlot) ? fromSlot : -1;

        /// <summary>
        /// The tile the hint takes to put <paramref name="word"/> in place: from the bank first, so the
        /// board the player built changes least, else from an unlocked slot; never from a locked one.
        /// </summary>
        public static (Source source, int index) RevealSource(string word, IReadOnlyList<string> bank,
            IReadOnlyList<string> slots, IReadOnlyList<bool> locked)
        {
            for (int i = 0; i < bank.Count; i++)
                if (Same(bank[i], word)) return (Source.Bank, i);
            for (int i = 0; i < slots.Count; i++)
                if (!IsLocked(locked, i) && Same(slots[i], word)) return (Source.Slot, i);
            return (Source.None, -1);
        }

        private static bool IsLocked(IReadOnlyList<bool> locked, int i) => locked != null && i < locked.Count && locked[i];

        private static bool Same(string a, string b) =>
            !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
