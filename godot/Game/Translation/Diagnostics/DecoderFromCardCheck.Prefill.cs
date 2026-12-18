using System;
using System.Linq;
using G3MM4.Translation;

namespace G3MM4.Game.Translation.Diagnostics
{
    public partial class DecoderFromCardCheck
    {
        /// <summary>
        /// The round opens with its difficulty's share of the answer already placed and locked, one
        /// slot always empty; then prefill is turned off so the later steps play an empty board.
        /// </summary>
        private void PrefillMatchesDifficulty()
        {
            var puzzle = Decoder.CurrentPuzzle;
            var correct = puzzle.correct_words;
            var rule = new TranslationPrefill { Easy = Decoder.PrefillEasy, Medium = Decoder.PrefillMedium, Hard = Decoder.PrefillHard };
            int expected = rule.CountFor(correct.Length, Decoder.Difficulty);
            var slots = Decoder.AnswerSlots;
            int locked = slots.Count(s => s.Locked);
            bool rightWords = slots.Select((s, i) => !s.Locked || string.Equals(s.Word, correct[i], StringComparison.OrdinalIgnoreCase)).All(ok => ok);
            int tiles = correct.Length + (puzzle.distractor_words?.Length ?? 0);
            Check(locked == expected && rightWords && slots.Any(s => s.Tile == null)
                  && Decoder.BankZone.GetTiles().Count == tiles - expected,
                  $"{Decoder.Difficulty} opens with {locked}/{correct.Length} words placed and locked (expected {expected}), one slot left empty");

            Decoder.PrefillEasy = Decoder.PrefillMedium = Decoder.PrefillHard = 0f;
        }
    }
}
