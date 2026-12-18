using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Translation.UI;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>
    /// The board as a playtester played it: a tile dropped in the wrong slot must move with a real drag (to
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

            // The playtester's mistake: the second word dropped in the first slot, then moved to its own.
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
            await Frames(2);

            // A finger jitters: 15 px of wobble stays a tap (drag threshold 24), and so does a drag
            // that wandered 30 px and came back near where it started.
            await FingerTap(first, new Vector2(15, 0), new Vector2(15, 12));
            await Frames(2);
            Check(first.GetParent() == slots[0], "a tap with 15 px of jitter still places the tile");
            await Frames(2);
            await FingerTap(first, new Vector2(30, 0), new Vector2(10, 5));
            await Frames(2);
            Check(first.GetParent() == Decoder.BankZone, "a tap that drifted past the drag threshold and came back still returns the tile");

            int events = _checkedEvents;
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && Decoder.StatusLabel.Text.StartsWith("Falta"),
                  $"DESCIFRAR with empty slots spends nothing and says what is missing ({Decoder.StatusLabel.Text})");

            // A playtest case: a distractor in the first slot and the first word one slot late.
            string distractor = puzzle.distractor_words?.FirstOrDefault(d => !words.Any(w => Same(w, d)));
            if (distractor == null || Same(words[0], words[1])) return await FinishByHand(puzzle, events);
            string[] wrong = words.Select((w, i) => i == 0 ? distractor : i == 1 ? words[0] : w).ToArray();
            for (int i = 0; i < words.Length; i++) BankTile(wrong[i])?.AcceptDrop(slots[i]);
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            int locked = slots.Count(s => s.Locked);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && !Decoder.ResultPanel.Visible && _checkedEvents == events
                  && Decoder.HintLabel.Text.Contains("cuervo") && Decoder.HintLabel.Text.Contains("rojos"),
                  $"a wrong DESCIFRAR gives a hint and the round goes on ({Decoder.HintLabel.Text})");
            Check(locked == words.Length - 2 && !slots[0].Locked && !slots[1].Locked && !slots[0].Tile.IsLocked && !slots[1].Tile.IsLocked,
                  $"right slots lock ({locked} of {words.Length}), the two wrong tiles stay movable");
            await Shot("decoder_hint.png");

            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && Decoder.StatusLabel.Text.StartsWith("Mueve") && Decoder.StatusLabel.Text.Contains("quedan 3"),
                  $"DESCIFRAR again on the same board spends nothing ({Decoder.StatusLabel.Text})");

            // The player fixes one slot with a drag (a swap); the crow's reveal fixes the other and wins.
            await MouseDrag(slots[1].Tile, slots[0]);
            Check(Same(slots[0].Word, words[0]) && Same(slots[1].Word, distractor), "dragging the late word onto the distractor swaps them");
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded && Decoder.ResultPanel.Visible && _checkedEvents == events + 1
                  && BankTile(distractor) != null,
                  $"a reveal that completes the board ends the round decoded, the displaced tile back in the bank ({Decoder.Phase})");
            await Shot("decoder_reveal_solves.png");
            return true;
        }

        private async Task<bool> FinishByHand(TranslationPuzzle puzzle, int events)
        {
            Place(puzzle.correct_words);
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded && _checkedEvents == events + 1, "a puzzle without distractors decodes (hint steps skipped)");
            return true;
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private WordTile BankTile(string word) =>
            Decoder.BankZone.GetTiles().Find(t => string.Equals(t.Word, word, StringComparison.OrdinalIgnoreCase));
    }
}
