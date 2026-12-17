using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Translation.UI;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>
    /// The board as Angi played it: a tile dropped in the wrong slot must move with a real drag (to
    /// another slot, swapping, or back to the bank) or a tap; a wrong DESCIFRAR gives a hint and keeps
    /// the round; the tracer's time follows the sentence.
    /// </summary>
    public partial class DecoderFromCardCheck
    {
        private float _minTime, _maxTime;

        private void ForceTime(float seconds)
        {
            Decoder.MinTimeSeconds = seconds;
            Decoder.MaxTimeSeconds = seconds;
        }

        private void RestoreTime()
        {
            Decoder.MinTimeSeconds = _minTime;
            Decoder.MaxTimeSeconds = _maxTime;
        }

        /// <summary>Plays the puzzle on the board from a fresh start and ends it decoded.</summary>
        private async Task<bool> PlayTheBoard(TranslationPuzzle puzzle)
        {
            string[] words = puzzle.correct_words;
            float expected = new TranslationTimeBudget().SecondsFor(puzzle, Decoder.Difficulty);
            Check(Math.Abs(Decoder.TimeLimit - expected) < 0.01f && Decoder.TimeLimit >= 45f,
                  $"the tracer's time follows the sentence: {Decoder.TimeLimit:0.0} s for {words.Length} words on {Decoder.Difficulty} (was 30-60 s fixed)");
            if (words.Length < 2) { Check(false, "the puzzle needs two answer words to test moving tiles"); return false; }
            var slots = Decoder.AnswerSlots;

            // Angi's mistake: the second word dropped in the first slot, then moved to its own.
            WordTile second = BankTile(words[1]);
            await MouseDrag(second, slots[0]);
            Check(second.GetParent() == slots[0], "a real drag drops a tile into an empty slot (the wrong one)");
            await MouseDrag(second, slots[1]);
            Check(second.GetParent() == slots[1] && slots[0].Tile == null, "a real drag moves a placed tile to another slot");
            await Shot("decoder_tile_moved.png");

            WordTile first = BankTile(words[0]);
            await MouseDrag(first, slots[1]);
            Check(first.GetParent() == slots[1] && second.GetParent() == Decoder.BankZone,
                  "dropping a bank tile on a full slot sends the slot's tile back to the bank");
            first.AcceptDrop(slots[0]);
            second.AcceptDrop(slots[1]);
            await MouseDrag(first, slots[1]);
            Check(first.GetParent() == slots[1] && second.GetParent() == slots[0], "dropping a placed tile on another full slot swaps them");
            await MouseDrag(second, Decoder.BankZone);
            Check(second.GetParent() == Decoder.BankZone && second.Visible, "a real drag returns a placed tile to the bank");

            await Click(first);
            await Frames(2);
            Check(first.GetParent() == Decoder.BankZone, "a click (tap) on a placed tile returns it to the bank");
            await Click(first);
            await Frames(2);
            Check(first.GetParent() == slots[0], "a click (tap) on a bank tile fills the first free slot");
            first.AcceptDrop(Decoder.BankZone);

            int events = _checkedEvents;
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && Decoder.StatusLabel.Text.StartsWith("Falta"),
                  $"DESCIFRAR with empty slots spends nothing and says what is missing ({Decoder.StatusLabel.Text})");

            // A wrong answer: a distractor in the first slot and the first word in the second (one slot
            // off, as Angi's «el»); without distractors, every word one slot off.
            string[] wrong = puzzle.distractor_words?.Length > 0
                ? words.Select((w, i) => i == 0 ? puzzle.distractor_words[0] : i == 1 ? words[0] : w).ToArray()
                : words.Select((_, i) => words[(i + 1) % words.Length]).ToArray();
            for (int i = 0; i < words.Length; i++) BankTile(wrong[i])?.AcceptDrop(slots[i]);
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            int locked = slots.Count(s => s.Locked);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && !Decoder.ResultPanel.Visible && _checkedEvents == events
                  && (Decoder.HintLabel.Text.Contains("cuervo") || Decoder.HintLabel.Text.Contains("cristal")),
                  $"a wrong DESCIFRAR gives a hint and the round goes on ({Decoder.HintLabel.Text})");
            Check(slots.All(s => s.Locked == (s.Tile?.IsLocked ?? false)) && slots.Where(s => !s.Locked).All(s => s.Tile != null && !s.Tile.IsLocked),
                  $"right slots lock ({locked}), wrong tiles stay movable");
            await Shot("decoder_hint.png");

            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            int lockedAfter = slots.Count(s => s.Locked);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && lockedAfter == Math.Min(words.Length, locked + 1),
                  $"the second wrong DESCIFRAR puts one more right word in place ({locked} → {lockedAfter} locked)");
            await Shot("decoder_hint_reveal.png");

            foreach (var slot in slots.Where(s => !s.Locked)) slot.Tile?.AcceptDrop(Decoder.BankZone);
            for (int i = 0; i < words.Length; i++)
                if (!slots[i].Locked) BankTile(words[i])?.AcceptDrop(slots[i]);
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded && _checkedEvents == events + 1,
                  "after the hints the right answer decodes, and only the end of the round is reported");
            return true;
        }

        private WordTile BankTile(string word) =>
            Decoder.BankZone.GetTiles().Find(t => string.Equals(t.Word, word, StringComparison.OrdinalIgnoreCase));
    }
}
