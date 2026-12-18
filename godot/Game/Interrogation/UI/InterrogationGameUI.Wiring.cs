using G3MM4.Game.Cases;
using G3MM4.Game.Inference;
using Godot;
using G3MM4.Game.Shared;
using G3MM4.Game.Speech.Data;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>Help tokens, input helpers and dependency resolution.</summary>
    public partial class InterrogationGameUI
    {
        /// <summary>
        /// An unfocused field gains focus with its whole text selected, so the next key replaces it;
        /// a field that already had focus keeps its caret.
        /// </summary>
        public void ActivateInputField()
        {
            if (InputField == null || !InputField.IsVisibleInTree()) return;
            if (InputField.HasFocus()) return;
            InputField.GrabFocus();
            InputField.CaretColumn = InputField.Text.Length;
            InputField.SelectAll();
        }

        private void SpawnHelpTokens()
        {
            if (TokensContainer == null || HelpTokenScene == null) return;
            foreach (Node child in NodeChildren.Of(TokensContainer))
            {
                TokensContainer.RemoveChild(child);
                child.QueueFree();
            }

            foreach (var token in AvailableTokens)
            {
                if (token == null) continue;
                var tile = HelpTokenScene.Instantiate<HelpTokenTile>();
                TokensContainer.AddChild(tile);
                tile.Visible = true;
                tile.Setup(token);
                tile.OnTokenClicked += OnTokenInsert;
            }
        }

        private void OnTokenInsert(string word)
        {
            if (InputField == null) return;
            string current = InputField.Text;
            InputField.Text = string.IsNullOrEmpty(current) ? word : current + " " + word;
            ActivateInputField();
        }

        private void ReportSendBlocked(string message, bool playerLanguage = false)
        {
            GD.PushWarning($"[InterrogationGameUI] {message}");
            _statusPresenter.SetStatusText(message);
            _chatView?.Add(ChatBubble.Role.Grammar, message, playerLanguage);
            ActivateInputField();
        }

        private void SetUiVisible(bool isVisible)
        {
            if (UiRoot != null) UiRoot.Visible = isVisible;
            else Visible = isVisible;
        }

        private bool IsUiVisible() =>
            Visible && (UiRoot == null || (UiRoot.Visible && UiRoot.IsVisibleInTree()));

        private void ResolveEngine()
        {
            if (_engine != null && (_engine is not GodotObject o || IsInstanceValid(o))) return;
            _engine = InferenceEngineBase.Find(this, InferenceEngine);
        }

        private void ResolveCaseController()
        {
            CaseController = CaseController.Resolve(this, CaseController);
        }

        // Grammar bubbles are G3MM4's language module talking, so they share her voice.
        private VoiceProfile VoiceFor(ChatBubble.Role role) =>
            role == ChatBubble.Role.Npc ? NpcProfile?.Voice : PlayerVoice;

        private void LogMissingSetupReferences()
        {
            if (_engine == null) GD.PushError("[InterrogationGameUI] No inference engine was found for the interrogation UI.");
            if (InputField == null) GD.PushError("[InterrogationGameUI] Input field reference is missing.");
            if (SendButton == null) GD.PushError("[InterrogationGameUI] Send button reference is missing.");
            if (ChatContent == null) GD.PushError("[InterrogationGameUI] Chat content reference is missing.");
            if (ChatBubbleScene == null) GD.PushError("[InterrogationGameUI] Chat bubble scene reference is missing.");
        }
    }
}
