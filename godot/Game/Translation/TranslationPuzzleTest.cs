using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation
{
    /// <summary>
    /// Smoke test for the Translation minigame's structured content generation.
    /// Put it next to an engine; press the trigger action to request a fresh
    /// puzzle and see the full <see cref="TranslationPuzzle"/> in the output.
    /// </summary>
    [GlobalClass]
    public partial class TranslationPuzzleTest : Node
    {
        [ExportGroup("Generation parameters")]
        /// <summary>Narrative theme that drives source-text vocabulary.</summary>
        [Export] public TranslationTopicTag Topic { get; set; } = TranslationTopicTag.Corporate;
        [Export] public TranslationDifficulty Difficulty { get; set; } = TranslationDifficulty.Medium;
        /// <summary>Optional grammar point ('past simple', 'passive voice'…). Empty for random.</summary>
        [Export] public string GrammarFocus { get; set; } = "";
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("Trigger")]
        [Export] public StringName TriggerAction { get; set; } = "translation_new_puzzle";

        private IInferenceEngine _engine;
        private CancellationTokenSource _cts;

        public override void _Ready() => _engine = InferenceEngineBase.Find(this, InferenceEngine);

        public override void _UnhandledInput(InputEvent e)
        {
            if (e.IsActionPressed(TriggerAction)) _ = GeneratePuzzle();
        }

        public override void _ExitTree()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async Task GeneratePuzzle()
        {
            if (_engine == null || _engine.State != ModelLoadState.Ready)
            {
                GD.PushWarning($"[TranslationPuzzleTest] Engine not ready (state: {_engine?.State}).");
                return;
            }
            if (_engine.IsGenerating)
            {
                GD.PushWarning("[TranslationPuzzleTest] A generation is already in progress.");
                return;
            }

            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            GD.Print("[TranslationPuzzleTest] Requesting puzzle…");

            try
            {
                var puzzle = await _engine.GenerateStructuredAsync<TranslationPuzzle>(
                    TranslationPuzzleTestPrompt.Build(Topic, Difficulty, GrammarFocus), TranslationPuzzle.JsonSchema, _cts.Token);
                if (IsInstanceValid(this)) GD.Print(TranslationPuzzleTestPrompt.Describe(puzzle));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                GD.PushError($"[TranslationPuzzleTest] Failed: {ex.Message}");
            }
        }
    }
}
