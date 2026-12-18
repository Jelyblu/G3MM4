using System;
using System.Collections.Generic;

namespace G3MM4.Translation
{
    /// <summary>
    /// How much of the answer the decoder places before the player starts: a share of the slots
    /// per difficulty, always leaving at least one empty so there is something to solve.
    /// </summary>
    public sealed class TranslationPrefill
    {
        public float Easy { get; set; } = 0.75f;
        public float Medium { get; set; } = 0.5f;
        public float Hard { get; set; } = 0.25f;

        public float ShareFor(TranslationDifficulty difficulty) => difficulty switch
        {
            TranslationDifficulty.Easy => Easy,
            TranslationDifficulty.Hard => Hard,
            _ => Medium,
        };

        /// <summary>
        /// Slots to fill for an answer of <paramref name="slotCount"/> words: the nearest whole number
        /// to the share (a tie rounds down, so the board never gets easier than asked), capped so one stays empty.
        /// </summary>
        public int CountFor(int slotCount, TranslationDifficulty difficulty)
        {
            if (slotCount <= 1) return 0;
            float share = Math.Clamp(ShareFor(difficulty), 0f, 1f);
            int count = (int)Math.Ceiling(slotCount * share - 0.5);
            return Math.Clamp(count, 0, slotCount - 1);
        }

        /// <summary>Which slots to fill: <see cref="CountFor"/> distinct indices chosen at random, ascending.</summary>
        public List<int> PickSlots(int slotCount, TranslationDifficulty difficulty, Random rng)
        {
            var indices = new List<int>();
            for (int i = 0; i < slotCount; i++) indices.Add(i);
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }
            var picked = indices.GetRange(0, CountFor(slotCount, difficulty));
            picked.Sort();
            return picked;
        }
    }
}
