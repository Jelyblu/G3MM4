using System;
using System.Diagnostics;
using System.Threading.Tasks;
using G3MM4.Game.Translation.UI;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>
    /// Headless live check (Scenes/Test/TranslationLiveCheck.tscn) of the decoder in
    /// TranslationTest: presses the new-puzzle action, waits for the live model's puzzle,
    /// drags the right tiles into the answer (the first with real mouse events), presses DECODE and expects success; then
    /// does the same for a Spanish-to-English hack request. Exits 0 when both pass.
    /// </summary>
    public partial class TranslationLiveCheck : Node
    {
        [Export] public TranslationGameUI TranslationUi { get; set; }
        [Export] public float TimeoutSeconds { get; set; } = 120f;
        /// <summary>Off: place all but the last answer word of the first puzzle and stay open, for screenshots.</summary>
        [Export] public bool RunToCompletion { get; set; } = true;

        private bool? _lastCheck;

        public override void _EnterTree()
        {
            if (TranslationUi != null) TranslationUi.PuzzleChecked += OnPuzzleChecked;
        }

        public override void _ExitTree()
        {
            if (TranslationUi != null && IsInstanceValid(TranslationUi)) TranslationUi.PuzzleChecked -= OnPuzzleChecked;
        }

        public override async void _Ready()
        {
            int failures = 0;
            try
            {
                var engine = TranslationUi.InferenceEngine;
                bool settled = await WaitUntil(() => engine.State == ModelLoadState.Ready || engine.State == ModelLoadState.Failed);
                if (!IsInstanceValid(this)) return;
                if (!settled || engine.State != ModelLoadState.Ready)
                {
                    GD.PrintErr($"[TranslationLiveCheck] Engine {engine.State} {engine.LastError}");
                    GetTree().Quit(1);
                    return;
                }

                Input.ParseInputEvent(new InputEventAction { Action = TranslationUi.NewPuzzleAction, Pressed = true });
                failures += await SolveCurrent("free generation EN→ES", null);
                if (!IsInstanceValid(this) || !RunToCompletion) return;

                TranslationUi.TranslateText("¿Dónde estabas anoche?", TranslationDirection.SpanishToEnglish);
                failures += await SolveCurrent("hack ES→EN", "¿Dónde estabas anoche?");
                if (!IsInstanceValid(this)) return;
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[TranslationLiveCheck] {ex}");
                failures++;
            }
            if (G3MM4.Game.Shared.RequiredWire.Warnings != 0)
            {
                GD.PrintErr($"[TranslationLiveCheck] a required export was left unwired ({G3MM4.Game.Shared.RequiredWire.Warnings})");
                failures++;
            }
            GD.Print(failures == 0 ? "[TranslationLiveCheck] OK" : $"[TranslationLiveCheck] FAILED ({failures})");
            // Let the DECODE click sound end so its player stops before quitting (no leak report at exit).
            await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this)) return;
            GetTree().Quit(failures == 0 ? 0 : 1);
        }

        private async Task<int> SolveCurrent(string label, string expectedSource)
        {
            var previous = TranslationUi.CurrentPuzzle;
            var clock = Stopwatch.StartNew();
            bool generated = await WaitUntil(() => TranslationUi.CurrentPuzzle != previous && TranslationUi.CurrentPuzzle != null);
            if (!IsInstanceValid(this)) return 1;
            if (!generated)
            {
                GD.PrintErr($"[TranslationLiveCheck] {label}: no puzzle. Status: {TranslationUi.StatusLabel?.Text}");
                return 1;
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this)) return 1;

            var p = TranslationUi.CurrentPuzzle;
            GD.Print($"[TranslationLiveCheck] {label} in {clock.Elapsed.TotalSeconds:0.0} s\n  source: {p.source_text}\n" +
                     $"  answer: {string.Join(" ", p.correct_words)}\n  distractors: {string.Join(", ", p.distractor_words)}\n" +
                     $"  bank tiles: {TranslationUi.BankZone.GetTiles().Count}, slots: {TranslationUi.AnswerSlots.Count}, time: {TranslationUi.TimeLimit:0} s");
            if (expectedSource != null && p.source_text != expectedSource)
            {
                GD.PrintErr($"[TranslationLiveCheck] {label}: source changed to \"{p.source_text}\"");
                return 1;
            }

            int placed = RunToCompletion ? p.correct_words.Length : p.correct_words.Length - 1;
            bool dragged = false;
            for (int i = 0; i < placed; i++)
            {
                // Slots the difficulty prefilled already hold their word and are locked.
                var slot = TranslationUi.AnswerSlots[i];
                if (slot.Locked) continue;
                string word = p.correct_words[i];
                var tile = TranslationUi.BankZone.GetTiles().Find(t => string.Equals(t.Word, word, StringComparison.OrdinalIgnoreCase));
                if (tile == null) { GD.PrintErr($"[TranslationLiveCheck] {label}: no tile for \"{word}\""); return 1; }
                // The first word placed goes through a real mouse drag so _GetDragData/_DropData are exercised.
                if (dragged) { tile.AcceptDrop(slot); continue; }
                dragged = true;
                await MouseDrag(tile, slot);
                if (!IsInstanceValid(this)) return 1;
                if (tile.GetParent() != slot || !tile.Visible)
                {
                    GD.PrintErr($"[TranslationLiveCheck] {label}: mouse drag of \"{word}\" did not land in the answer zone");
                    return 1;
                }
            }

            if (!RunToCompletion) return 0;
            _lastCheck = null;
            TranslationUi.CheckBtn.EmitSignal(BaseButton.SignalName.Pressed);
            GD.Print($"[TranslationLiveCheck] {label}: result \"{TranslationUi.ResultLabel.Text}\"");
            return _lastCheck == true ? 0 : 1;
        }

        private void OnPuzzleChecked(TranslationPuzzle puzzle, TranslationDirection direction, bool correct) => _lastCheck = correct;

        private async Task MouseDrag(Control tile, Control target)
        {
            Vector2 from = tile.GetGlobalRect().GetCenter();
            Vector2 to = target.GetGlobalRect().GetCenter();
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = from, GlobalPosition = from });
            const int steps = 12;
            for (int i = 1; i <= steps && IsInstanceValid(this); i++)
            {
                Vector2 at = from.Lerp(to, i / (float)steps);
                await Push(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = at, GlobalPosition = at, Relative = (to - from) / steps });
            }
            if (!IsInstanceValid(this)) return;
            await Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = to, GlobalPosition = to });
        }

        private async Task Push(InputEvent e)
        {
            GetViewport().PushInput(e, true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            var clock = Stopwatch.StartNew();
            while (!condition() && clock.Elapsed.TotalSeconds < TimeoutSeconds)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!IsInstanceValid(this)) return false;
            }
            return condition();
        }
    }
}
