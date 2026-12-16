using System;
using System.Threading;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using G3MM4.Interrogation;
using Godot;

namespace G3MM4.Game.Interrogation.Diagnostics
{
    /// <summary>
    /// Minimal end-to-end smoke test for the structured-output pipeline.
    /// Put it under (or point it at) an engine node (GemmaEngine), wait for
    /// the engine to report Ready, then press the trigger key. The NPC
    /// response is printed to the output. Unity polled the key each frame;
    /// here the key press arrives as an unhandled input event.
    /// </summary>
    [GlobalClass]
    public partial class InterrogationTest : Node
    {
        [ExportGroup("NPC")]
        [Export(PropertyHint.MultilineText)] public string SystemPrompt { get; set; } =
            "You are Kaito, a hostile cyberpunk informant in a neon-lit bar. " +
            "You distrust corporate agents. The player is trying to extract " +
            "information about Server Zeta. Always respond in English, in character. " +
            "Score tension_level negatively when the player is rude OR when their " +
            "English grammar is clearly wrong; positively when they are respectful " +
            "and grammatically correct. " +
            "If the player's English has a clear grammar mistake, give a very short " +
            "correction in grammar_feedback (in English, one sentence, e.g. " +
            "\"Use 'could you' instead of 'can you me'.\"). " +
            "If grammar is fine, leave grammar_feedback as an empty string.";

        [Export(PropertyHint.MultilineText)] public string PlayerInput { get; set; } =
            "Hey, I need information about Server Zeta. Could you help me?";

        [ExportGroup("Trigger")]
        [Export] public Key TriggerKey { get; set; } = Key.Space;
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        private IInferenceEngine _engine;
        private CancellationTokenSource _cts;

        public override void _Ready() => _engine = InferenceEngineBase.Find(this, InferenceEngine);

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventKey { Pressed: true, Echo: false } key && key.Keycode == TriggerKey)
                RunInterrogation();
        }

        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public async void RunInterrogation()
        {
            if (_engine == null || _engine.State != ModelLoadState.Ready)
            {
                GD.PushWarning($"[InterrogationTest] Engine not ready (state: {_engine?.State}).");
                return;
            }
            if (_engine.IsGenerating)
            {
                GD.PushWarning("[InterrogationTest] A generation is already in progress.");
                return;
            }

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            string prompt =
                $"{SystemPrompt}\n\nPlayer says: \"{PlayerInput}\"\n\n" +
                "Produce the interrogation response now.";

            GD.Print("[InterrogationTest] Sending prompt…");

            try
            {
                var result = await _engine.GenerateStructuredAsync<InterrogationResponse>(
                    prompt, InterrogationResponse.JsonSchema, _cts.Token);

                GD.Print(
                    "[InterrogationTest] ✓ Response received:\n" +
                    $"  npc_dialogue: {result.npc_dialogue}\n" +
                    $"  tension_level: {result.tension_level:+0.00;-0.00;0.00}\n" +
                    $"  grammar_feedback: {(string.IsNullOrEmpty(result.grammar_feedback) ? "(none)" : result.grammar_feedback)}");
            }
            catch (OperationCanceledException) { /* cancelled */ }
            catch (Exception ex)
            {
                GD.PushError($"[InterrogationTest] Failed: {ex.Message}");
            }
        }
    }
}
