using System;
using System.Threading;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Chat
{
    /// <summary>
    /// High-level chat manager that connects the inference engine with the UI. The engine is the
    /// exported one, else the nearest ancestor engine (Unity: same GameObject), else the active one.
    /// </summary>
    public partial class GemmaChatManager : Node
    {
        [Export] public GemmaChatUI ChatUI { get; set; }
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        /// <summary>System prompt prepended to every user message. {0} is the user input.</summary>
        [Export(PropertyHint.MultilineText)]
        public string PromptTemplate { get; set; } =
            "<start_of_turn>user\n{0}<end_of_turn>\n<start_of_turn>model\n";

        private IInferenceEngine _engine;
        private CancellationTokenSource _genCts;

        // Unity subscribed in OnEnable: a reparent (exit + enter tree) must keep the handlers.
        public override void _EnterTree()
        {
            if (ChatUI == null || !IsInstanceValid(ChatUI)) return;
            ChatUI.OnUserSubmit += HandleUserSubmit;
            ChatUI.OnStopRequested += HandleStop;
        }

        public override void _Ready()
        {
            _engine = InferenceEngineBase.Find(this, InferenceEngine);
            if (_engine == null)
            {
                GD.PushError("[GemmaChatManager] No InferenceEngineBase found for this node.");
                SetProcess(false);
                return;
            }

            if (ChatUI == null)
            {
                GD.PushError("[GemmaChatManager] GemmaChatUI reference not set.");
                SetProcess(false);
            }
        }

        public override void _ExitTree()
        {
            if (ChatUI == null || !IsInstanceValid(ChatUI)) return;
            ChatUI.OnUserSubmit -= HandleUserSubmit;
            ChatUI.OnStopRequested -= HandleStop;
        }

        // Unity cancelled in OnDestroy, not on disable, so a reparent keeps a running answer.
        public override void _Notification(int what)
        {
            if (what != NotificationPredelete) return;
            _genCts?.Cancel();
            _genCts?.Dispose();
            _genCts = null;
        }

        public override void _Process(double delta)
        {
            // Keep the UI informed about engine state.
            ChatUI.SetEngineState(_engine.State, _engine.IsGenerating);
        }

        private void HandleUserSubmit(string userText)
        {
            if (string.IsNullOrWhiteSpace(userText)) return;
            if (_engine == null) return;
            if (_engine.State != ModelLoadState.Ready) return;
            if (_engine.IsGenerating) return;

            ChatUI.AddMessage(ChatRole.User, userText);
            string prompt = string.Format(PromptTemplate, userText);

            _genCts?.Dispose();
            _genCts = new CancellationTokenSource();

            int botMsgIndex = ChatUI.AddMessage(ChatRole.Bot, "");

            _engine.GenerateResponseStreaming(
                prompt,
                onToken: token =>
                {
                    if (IsInstanceValid(ChatUI)) ChatUI.AppendToMessage(botMsgIndex, token);
                },
                onComplete: _ =>
                {
                    if (IsInstanceValid(ChatUI)) ChatUI.FinishMessage(botMsgIndex);
                },
                onError: ex =>
                {
                    if (!IsInstanceValid(ChatUI)) return;
                    ChatUI.AppendToMessage(botMsgIndex, $"\n[Error: {ex.Message}]");
                    ChatUI.FinishMessage(botMsgIndex);
                },
                ct: _genCts.Token);
        }

        private void HandleStop() => _genCts?.Cancel();

        /// <summary>Clear chat history and reset the engine session/KV-cache.</summary>
        public void ClearConversation()
        {
            _genCts?.Cancel();
            ChatUI.ClearMessages();

            if (_engine != null && _engine.State == ModelLoadState.Ready)
                _engine.ResetSession();
        }
    }
}
