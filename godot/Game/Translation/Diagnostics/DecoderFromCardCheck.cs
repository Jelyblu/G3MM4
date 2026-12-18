using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Reconstruction.UI;
using G3MM4.Game.Speech;
using G3MM4.Game.Translation.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>
    /// Headless check (Scenes/Test/DecoderFromCardCheck.tscn) of the decoder opened from an
    /// inspection card, against live Ollama: «Traducir» on the card opens it on top; a traced-out
    /// and a failed round can be retried; tiles move between slots and the bank by drag and tap, and
    /// a wrong answer gives a hint (DecoderFromCardCheck.Board.cs); every result can be closed (header ✕ included); closing
    /// returns to the card and drops a request still running; a failed request leaves NUEVA SEÑAL
    /// usable (<see cref="FailingDecoder"/> runs on a StubEngine that never gives a puzzle); a
    /// 40-word signal fits and can be solved; Escape closes the decoder before a reconstruction
    /// under it. Steps are in DecoderFromCardCheck.Steps.cs. User args: --quit-when-done, --shots-dir=/abs.
    /// </summary>
    public partial class DecoderFromCardCheck : Node
    {
        private const string Tag = "[DecoderFromCard]";

        [Export] public CaseInterestInspectionUI Card { get; set; }
        [Export] public TranslationGameUI Decoder { get; set; }
        [Export] public TranslationGameUI FailingDecoder { get; set; }
        [Export] public ReconstructionGameUI Reconstruction { get; set; }
        [Export] public float TimeoutSeconds { get; set; } = 180f;

        private bool _ok = true;
        private int _checkedEvents;

        public override void _EnterTree()
        {
            if (Decoder != null) Decoder.PuzzleChecked += OnPuzzleChecked;
        }

        public override void _ExitTree()
        {
            if (Decoder != null && IsInstanceValid(Decoder)) Decoder.PuzzleChecked -= OnPuzzleChecked;
        }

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
            _minTime = Decoder.MinTimeSeconds;
            _maxTime = Decoder.MaxTimeSeconds;
            var engine = Decoder.InferenceEngine;
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed)) return;
            if (!Check(engine.State == ModelLoadState.Ready, $"Ollama is ready ({engine.LastError})")) return;

            Card.ShowDetectiveMessage("WINE GLASS",
                "A half-empty glass of red wine. Lipstick on the rim, still warm.", "", "Shard added to inventory");
            Check(Card.ScanVoice != null && Card.DetectiveVoice != null && Card.ScanVoice != Card.DetectiveVoice
                && SpeakerVoice.Of(Card.InfoLabel) == Card.ScanVoice && SpeakerVoice.Of(Card.DetectiveLabel) == Card.DetectiveVoice,
                "the card's scan is read in G3MM4's voice and the comment in Marius's (speech.md)");
            if (!await OpenFromCard()) return;
            Check(Decoder.Visible && Decoder.Layer > Card.Layer, $"the decoder (layer {Decoder.Layer}) opens above the card (layer {Card.Layer})");
            Check(Decoder.GetNode<Control>("Background").MouseFilter == Control.MouseFilterEnum.Stop, "the decoder's backdrop blocks clicks to the card");
            await Shot("decoder_from_card.png");
            Check(Decoder.SourceSpeakButton?.Allowed == true, "an English signal can be listened to (speech.md)");
            PrefillMatchesDifficulty();

            if (!await RetryAndResults()) return;
            if (!await CloseDropsTheRequest()) return;
            if (!await FailedRequestLeavesAWayForward()) return;
            if (!await LongSignalFits()) return;
            await EscapeOrder();
        }

        private void OnPuzzleChecked(G3MM4.Translation.TranslationPuzzle puzzle, G3MM4.Translation.TranslationDirection direction, bool correct) =>
            _checkedEvents++;

        private static TranslatableTextButton TranslateButtonOf(Control label) =>
            label.GetNodeOrNull<TranslatableTextButton>(TranslatableTextButton.ButtonName);

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            _ok &= condition;
            return condition;
        }

        private async Task Click(Control target)
        {
            Vector2 at = target.GetGlobalRect().GetCenter();
            await Push(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at });
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
        }

        private Task MouseDrag(Control tile, Control target) => MouseDrag(tile, target.GetGlobalRect().GetCenter());

        private async Task MouseDrag(Control tile, Vector2 to)
        {
            Vector2 from = tile.GetGlobalRect().GetCenter();
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = from, GlobalPosition = from });
            const int steps = 12;
            for (int i = 1; i <= steps && IsInstanceValid(this); i++)
            {
                Vector2 at = from.Lerp(to, i / (float)steps);
                await Push(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = at, GlobalPosition = at, Relative = (to - from) / steps });
            }
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = to, GlobalPosition = to });
        }

        /// <summary>A finger tap: press, wander through <paramref name="path"/> (offsets from the centre), release at the last one.</summary>
        private async Task FingerTap(Control target, params Vector2[] path)
        {
            Vector2 at = target.GetGlobalRect().GetCenter();
            await Push(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at });
            Vector2 last = at;
            foreach (var offset in path)
            {
                Vector2 p = at + offset;
                await Push(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = p, GlobalPosition = p, Relative = p - last });
                last = p;
            }
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = last, GlobalPosition = last });
        }

        private async Task Push(InputEvent e)
        {
            GetViewport().PushInput(e, true);
            await Frames(1);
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
