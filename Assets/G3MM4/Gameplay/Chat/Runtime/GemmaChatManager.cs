using System;
using System.Threading;
using UnityEngine;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Chat.Runtime
{
    /// <summary>
    /// High-level chat manager that connects the inference engine with the UI.
    /// Attach to a GameObject alongside a concrete <see cref="InferenceEngineBase"/>.
    /// </summary>
    public class GemmaChatManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GemmaChatUI _chatUI;

        [Header("Prompt Template")]
        [Tooltip("System prompt prepended to every user message. Use {0} for the user input.")]
        [TextArea(3, 8)]
        [SerializeField] private string _promptTemplate =
            "<start_of_turn>user\n{0}<end_of_turn>\n<start_of_turn>model\n";

        private IInferenceEngine _engine;
        private CancellationTokenSource _genCts;

        private void Awake()
        {
            _engine = GetComponent<InferenceEngineBase>();
            if (_engine == null)
            {
                Debug.LogError("[GemmaChatManager] No InferenceEngineBase found on this GameObject.");
                enabled = false;
                return;
            }

            if (_chatUI == null)
            {
                Debug.LogError("[GemmaChatManager] GemmaChatUI reference not set.");
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            _chatUI.OnUserSubmit += HandleUserSubmit;
            _chatUI.OnStopRequested += HandleStop;
        }

        private void OnDisable()
        {
            _chatUI.OnUserSubmit -= HandleUserSubmit;
            _chatUI.OnStopRequested -= HandleStop;
        }

        private void Update()
        {
            // Keep UI informed about engine state.
            _chatUI.SetEngineState(_engine.State, _engine.IsGenerating);
        }

        private void OnDestroy()
        {
            _genCts?.Cancel();
            _genCts?.Dispose();
        }

        // ── User actions ───────────────────────────────────────────────

        private void HandleUserSubmit(string userText)
        {
            if (string.IsNullOrWhiteSpace(userText)) return;
            if (_engine.State != ModelLoadState.Ready) return;
            if (_engine.IsGenerating) return;

            _chatUI.AddMessage(ChatRole.User, userText);
            string prompt = string.Format(_promptTemplate, userText);

            // Start streaming response.
            _genCts?.Dispose();
            _genCts = new CancellationTokenSource();

            int botMsgIndex = _chatUI.AddMessage(ChatRole.Bot, "");

            _engine.GenerateResponseStreaming(
                prompt,
                onToken: token => _chatUI.AppendToMessage(botMsgIndex, token),
                onComplete: fullResponse =>
                {
                    _chatUI.FinishMessage(botMsgIndex);
                },
                onError: ex =>
                {
                    _chatUI.AppendToMessage(botMsgIndex, $"\n[Error: {ex.Message}]");
                    _chatUI.FinishMessage(botMsgIndex);
                },
                ct: _genCts.Token
            );
        }

        private void HandleStop()
        {
            _genCts?.Cancel();
        }

        /// <summary>Clear chat history and reset the engine session/KV-cache.</summary>
        public void ClearConversation()
        {
            _genCts?.Cancel();
            _chatUI.ClearMessages();

            if (_engine.State == ModelLoadState.Ready)
                _engine.ResetSession();
        }
    }
}
