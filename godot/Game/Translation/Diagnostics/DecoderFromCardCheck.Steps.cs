using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Reconstruction;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    public partial class DecoderFromCardCheck
    {
        private const string LongSignal =
            "The night shift guard swears that nobody entered the archive after midnight, but the badge reader logged " +
            "three entries, the coffee machine was still warm at dawn, and someone left a torn receipt from the hotel bar under the desk.";

        private async Task<bool> OpenFromCard()
        {
            if (!await WaitUntil(() => TranslateButtonOf(Card.InfoLabel) != null)) return false;
            await Frames(2);
            TranslateButtonOf(Card.InfoLabel).EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitForPuzzle(Decoder, "Traducir on the card")) return false;
            await Frames(10);
            return true;
        }

        private async Task<bool> RetryAndResults()
        {
            ForceTime(1.5f);
            var first = Decoder.CurrentPuzzle;
            Decoder.NewBtn.EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitForPuzzle(Decoder, "NUEVA SEÑAL")) return false;
            Check(Decoder.CurrentPuzzle != first, "NUEVA SEÑAL brings another puzzle");
            if (!await WaitUntil(() => Decoder.Phase == TranslationDecoderPhase.TracedOut)) return false;
            await Frames(10);
            Check(Decoder.ResultPanel.Visible && Decoder.RetryBtn.IsVisibleInTree() && Decoder.ResultNewBtn.IsVisibleInTree()
                  && Decoder.ResultCloseBtn.IsVisibleInTree(), "a traced-out round offers retry, new signal and close");
            Check(Decoder.ResultLabel.GetLineCount() == 1, $"the result title fits one line ({Decoder.ResultLabel.Text})");
            await Shot("decoder_failure.png");

            RestoreTime();
            var puzzle = Decoder.CurrentPuzzle;
            int attempts = Decoder.MaxWrongAttempts;
            Decoder.MaxWrongAttempts = 1;
            Decoder.RetryBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            Check(NotWaiting(Decoder), "REINTENTAR asks no model, so no waiting line");
            int tiles = puzzle.correct_words.Length + (puzzle.distractor_words?.Length ?? 0);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && Decoder.CurrentPuzzle == puzzle && !Decoder.ResultPanel.Visible
                  && Decoder.BankZone.GetTiles().Count == tiles && Decoder.AnswerSlots.All(s => s.Tile == null),
                  "retry puts the same signal back on a fresh board");

            Place(puzzle.correct_words.Skip(1).Append(puzzle.correct_words[0]).ToArray());
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            Check(Decoder.Phase == TranslationDecoderPhase.WrongAnswer && Decoder.RetryBtn.IsVisibleInTree()
                  && Decoder.SolutionLabel.Text.Contains(string.Join(" ", puzzle.correct_words)),
                  $"the last wrong attempt ends the round with the solution and retry ({Decoder.Phase})");
            await Shot("decoder_wrong.png");

            Decoder.MaxWrongAttempts = attempts;
            Decoder.RetryBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            if (!await PlayTheBoard(puzzle)) return false;
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded && !Decoder.RetryBtn.IsVisibleInTree()
                  && Decoder.ResultCloseBtn.IsVisibleInTree(), "a decoded signal offers new signal and close, not retry");
            await Shot("decoder_success.png");

            await Click(Decoder.CloseBtn);
            await Frames(5);
            Check(!Decoder.Visible && Card.Root.Visible, "the header ✕ works over the result card and returns to the card as it was");
            await Shot("back_to_card.png");
            return true;
        }

        private async Task<bool> CloseDropsTheRequest()
        {
            var engine = Decoder.InferenceEngine;
            int events = _checkedEvents;
            ForceTime(1.5f);
            Decoder.TranslateText("Nobody saw the courier leave the lobby.");
            await Frames(5);
            Check(Decoder.Phase == TranslationDecoderPhase.Loading && Waiting(Decoder), "the waiting line shows while the request runs");
            await Shot("thinking.png");
            Decoder.Close();
            Check(NotWaiting(Decoder), "closing hides the waiting line");
            if (!await WaitUntil(() => !engine.IsGenerating)) return false;
            Check(NotWaiting(Decoder), "the dropped reply does not bring the waiting line back");
            await ToSignal(GetTree().CreateTimer(3.0), SceneTreeTimer.SignalName.Timeout);
            Check(!Decoder.Visible && Decoder.Phase == TranslationDecoderPhase.Idle && Decoder.CurrentPuzzle == null
                  && _checkedEvents == events, $"a reply that arrives after closing is dropped, not played hidden ({Decoder.Phase})");
            RestoreTime();

            Decoder.TranslateText("Nobody saw the courier leave the lobby.");
            await Frames(5);
            Decoder.Close();
            const string second = "The wine glass was still warm.";
            Decoder.TranslateText(second);
            if (!await WaitForPuzzle(Decoder, "reopened while the old request runs")) return false;
            Check(Decoder.CurrentPuzzle.source_text?.Trim() == second,
                  $"reopening while the old request runs shows the new signal (\"{Decoder.CurrentPuzzle.source_text}\")");
            Decoder.Close();
            return true;
        }

        private async Task<bool> FailedRequestLeavesAWayForward()
        {
            FailingDecoder.TranslateText("The vault opens at dawn.");
            Check(FailingDecoder.Phase != TranslationDecoderPhase.Loading || Waiting(FailingDecoder), "the failing request shows the waiting line while it runs");
            if (!await WaitUntil(() => FailingDecoder.Phase == TranslationDecoderPhase.Idle)) return false;
            await Frames(5);
            Check(NotWaiting(FailingDecoder), "a failed request hides the waiting line and lights the board");
            Check(!FailingDecoder.NewBtn.Disabled && FailingDecoder.CheckBtn.Disabled && FailingDecoder.SourceLabel.Text == "SIN SEÑAL",
                  $"a failed request leaves NUEVA SEÑAL enabled ({FailingDecoder.StatusLabel.Text})");
            await Shot("decoder_request_failed.png");
            FailingDecoder.Close();
            return true;
        }

        private async Task<bool> LongSignalFits()
        {
            Decoder.TranslateText(LongSignal);
            if (!await WaitForPuzzle(Decoder, "the long signal")) return false;
            await Frames(20);
            var p = Decoder.CurrentPuzzle;
            int words = LongSignal.Split(' ').Length;
            var layout = Decoder.LayoutFrame.Content.GetGlobalRect();
            Check(layout.Position.Y >= Decoder.TracerBar.GetGlobalRect().End.Y
                  && Decoder.BankZone.GetGlobalRect().End.Y <= Decoder.NewBtn.GetGlobalRect().Position.Y,
                  $"a {words}-word signal ({p.correct_words.Length} answer words, {Decoder.BankZone.GetTiles().Count} tiles) fits between header and buttons at scale {Decoder.LayoutFrame.ContentScale:0.00}");
            await Shot("decoder_long_40.png");

            var firstTile = Decoder.BankZone.GetTiles().Find(t => string.Equals(t.Word, p.correct_words[0], StringComparison.OrdinalIgnoreCase));
            await MouseDrag(firstTile, Decoder.AnswerSlots[0]);
            Check(firstTile.GetParent() == Decoder.AnswerSlots[0], "a real mouse drag lands on the shrunk board");
            Place(p.correct_words.Skip(1).ToArray(), from: 1);
            await Frames(5);
            Check(Decoder.BankZone.GetGlobalRect().End.Y <= Decoder.NewBtn.GetGlobalRect().Position.Y, "the board still fits with the answer filled");
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded, $"the long signal can be solved ({Decoder.Phase})");
            await Shot("decoder_long_40_solved.png");
            Decoder.Close();
            return true;
        }

        private async Task EscapeOrder()
        {
            Reconstruction.Open(GD.Load<ReconstructionPuzzle>("res://Data/Reconstruction/Tutorial_BrokenWindow.tres"));
            Card.Root.Visible = false; // the card sits above the reconstruction and would take the clicks
            await Frames(3);
            var reconTile = Reconstruction.BankZone.GetTiles()[0];
            await Click(reconTile);
            await Frames(2);
            bool toAnswer = reconTile.GetParent() == Reconstruction.AnswerZone;
            await Click(reconTile);
            await Frames(2);
            Check(toAnswer && reconTile.GetParent() == Reconstruction.BankZone, "the reconstruction's tiles move between bank and answer with a tap too");
            Card.Root.Visible = true;
            if (!await OpenFromCard()) return;
            var escape = new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true };
            GetViewport().PushInput(escape, true);
            await Frames(3);
            Check(!Decoder.Visible && Reconstruction.IsOpen && Card.Root.Visible, "Escape closes the decoder, not the reconstruction under it");
            GetViewport().PushInput(escape, true);
            await Frames(3);
            Check(!Reconstruction.IsOpen, "a second Escape closes the reconstruction");
        }

        private void Place(string[] words, int from = 0)
        {
            for (int i = 0; i < words.Length; i++)
                BankTile(words[i])?.AcceptDrop(Decoder.AnswerSlots[from + i]);
        }
    }
}
