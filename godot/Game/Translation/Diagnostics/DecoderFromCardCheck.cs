using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Translation.UI;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>
    /// Headless check (Scenes/Test/DecoderFromCardCheck.tscn) of the decoder opened from an
    /// inspection card, against live Ollama: «Traducir» on the card's text opens it on top, a
    /// traced-out and a wrong round can be retried, every result can be closed, and closing (button
    /// or Escape) returns to the card untouched. User args: --quit-when-done, --shots-dir=/abs.
    /// </summary>
    public partial class DecoderFromCardCheck : Node
    {
        private const string Tag = "[DecoderFromCard]";

        [Export] public CaseInterestInspectionUI Card { get; set; }
        [Export] public TranslationGameUI Decoder { get; set; }
        [Export] public float TimeoutSeconds { get; set; } = 120f;

        private bool _ok = true;

        public override async void _Ready()
        {
            GetWindow().Size = new Vector2I(1920, 1080);
            try { await Run(); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); _ok = false; }
            GD.Print(_ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (!OS.GetCmdlineUserArgs().Contains("--quit-when-done")) return;
            await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
            if (IsInstanceValid(this)) GetTree().Quit(_ok ? 0 : 1);
        }

        private async Task Run()
        {
            var engine = Decoder.InferenceEngine;
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed)) return;
            if (!Check(engine.State == ModelLoadState.Ready, $"Ollama is ready ({engine.LastError})")) return;

            Card.ShowDetectiveMessage("WINE GLASS",
                "A half-empty glass of red wine. Lipstick on the rim, still warm.", "", "Shard added to inventory");
            if (!await OpenFromCard()) return;
            Check(Decoder.Visible && Decoder.Layer > Card.Layer, $"the decoder (layer {Decoder.Layer}) opens above the card (layer {Card.Layer})");
            var blocker = Decoder.GetNode<Control>("Background");
            Check(blocker.MouseFilter == Control.MouseFilterEnum.Stop, "the decoder's backdrop blocks clicks to the card");
            await Shot("decoder_from_card.png");

            var puzzle = Decoder.CurrentPuzzle;
            float limit = Decoder.BaseTimeLimit;
            Decoder.BaseTimeLimit = 1.5f;
            if (!await WaitUntil(() => Decoder.Phase == TranslationDecoderPhase.Solving)) return;
            Decoder.NewBtn.EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitUntil(() => Decoder.CurrentPuzzle != puzzle && Decoder.Phase == TranslationDecoderPhase.Solving)) return;
            if (!await WaitUntil(() => Decoder.Phase == TranslationDecoderPhase.TracedOut)) return;
            await Frames(10);
            Check(Decoder.ResultPanel.Visible && Decoder.RetryBtn.IsVisibleInTree() && Decoder.ResultNewBtn.IsVisibleInTree()
                  && Decoder.ResultCloseBtn.IsVisibleInTree(), "a traced-out round offers retry, new signal and close");
            Check(Decoder.ResultLabel.GetLineCount() == 1, $"the result title fits one line ({Decoder.ResultLabel.Text})");
            await Shot("decoder_failure.png");

            Decoder.BaseTimeLimit = limit;
            puzzle = Decoder.CurrentPuzzle;
            Decoder.RetryBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            int tiles = puzzle.correct_words.Length + (puzzle.distractor_words?.Length ?? 0);
            Check(Decoder.Phase == TranslationDecoderPhase.Solving && Decoder.CurrentPuzzle == puzzle && !Decoder.ResultPanel.Visible
                  && Decoder.BankZone.GetTiles().Count == tiles, "retry puts the same signal back on a fresh board");

            Place(puzzle.correct_words.Reverse().ToArray());
            await Frames(10);
            await Shot("decoder_answer.png");
            Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            bool wrong = Decoder.Phase == TranslationDecoderPhase.WrongAnswer;
            Check(!wrong || Decoder.RetryBtn.IsVisibleInTree(), $"a wrong answer offers retry ({Decoder.Phase})");
            if (wrong)
            {
                await Shot("decoder_wrong.png");
                Decoder.RetryBtn.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(3);
                Place(puzzle.correct_words);
                Decoder.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(10);
            }
            Check(Decoder.Phase == TranslationDecoderPhase.Decoded && !Decoder.RetryBtn.IsVisibleInTree()
                  && Decoder.ResultCloseBtn.IsVisibleInTree(), "a decoded signal offers new signal and close, not retry");
            await Shot("decoder_success.png");

            Decoder.ResultCloseBtn.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            Check(!Decoder.Visible && Card.Root.Visible, "closing the decoder leaves the card as it was");
            await Shot("back_to_card.png");

            if (!await OpenFromCard()) return;
            var escape = new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true };
            GetViewport().PushInput(escape, true);
            await Frames(3);
            Check(!Decoder.Visible && Card.Root.Visible, "Escape closes the decoder, not the card under it");
        }

        private async Task<bool> OpenFromCard()
        {
            var previous = Decoder.CurrentPuzzle;
            if (!await WaitUntil(() => TranslateButtonOf(Card.InfoLabel) != null)) return false;
            await Frames(2);
            TranslateButtonOf(Card.InfoLabel).EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitUntil(() => Decoder.CurrentPuzzle != previous && Decoder.Phase == TranslationDecoderPhase.Solving)) return false;
            await Frames(10);
            return true;
        }

        private void Place(string[] words)
        {
            foreach (var word in words)
            {
                var tile = Decoder.BankZone.GetTiles().Find(t => string.Equals(t.Word, word, StringComparison.OrdinalIgnoreCase));
                tile?.AcceptDrop(Decoder.AnswerZone);
            }
        }

        private static TranslatableTextButton TranslateButtonOf(Control label) =>
            label.GetNodeOrNull<TranslatableTextButton>(TranslatableTextButton.ButtonName);

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            _ok &= condition;
            return condition;
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null || DisplayServer.GetName() == "headless") return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count && IsInstanceValid(this); i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr($"{Tag} timed out"); _ok = false; return false; }
                await Frames(1);
            }
            return true;
        }
    }
}
