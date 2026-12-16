using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Minimal end-to-end smoke test for the structured-output pipeline.
    /// Attach to a GameObject that already has an InferenceEngineBase
    /// component (OllamaEngine in the Editor, MediaPipeEngine on Android).
    ///
    /// Enter Play mode, wait for the engine to report Ready, then press
    /// the test key. The NPC response is logged to the Console.
    /// </summary>
    [RequireComponent(typeof(InferenceEngineBase))]
    public class InterrogationTest : MonoBehaviour
    {
        [Header("NPC")]
        [TextArea(3, 10)]
        [SerializeField] private string _systemPrompt =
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

        [TextArea(2, 5)]
        [SerializeField] private string _playerInput =
            "Hey, I need information about Server Zeta. Could you help me?";

        [Header("Trigger")]
        [SerializeField] private Key _triggerKey = Key.Space;

        private IInferenceEngine _engine;
        private CancellationTokenSource _cts;

        private void Awake()
        {
            _engine = GetComponent<InferenceEngineBase>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[_triggerKey].wasPressedThisFrame)
                _ = RunInterrogation();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }

        private async System.Threading.Tasks.Task RunInterrogation()
        {
            if (_engine.State != ModelLoadState.Ready)
            {
                Debug.LogWarning($"[InterrogationTest] Engine not ready (state: {_engine.State}).");
                return;
            }
            if (_engine.IsGenerating)
            {
                Debug.LogWarning("[InterrogationTest] A generation is already in progress.");
                return;
            }

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            string prompt =
                $"{_systemPrompt}\n\nPlayer says: \"{_playerInput}\"\n\n" +
                "Produce the interrogation response now.";

            Debug.Log("[InterrogationTest] Sending prompt…");

            try
            {
                var result = await _engine.GenerateStructuredAsync<InterrogationResponse>(
                    prompt, InterrogationResponse.JsonSchema, _cts.Token);

                Debug.Log(
                    $"[InterrogationTest] ✓ Response received:\n" +
                    $"  npc_dialogue: {result.npc_dialogue}\n" +
                    $"  tension_level: {result.tension_level:+0.00;-0.00;0.00}\n" +
                    $"  grammar_feedback: {(string.IsNullOrEmpty(result.grammar_feedback) ? "(none)" : result.grammar_feedback)}");
            }
            catch (System.OperationCanceledException) { /* cancelled */ }
            catch (System.Exception ex)
            {
                Debug.LogError($"[InterrogationTest] Failed: {ex.Message}");
            }
        }
    }
}
