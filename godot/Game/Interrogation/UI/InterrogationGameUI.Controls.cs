using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>Keyboard send and the STOP / EXIT button.</summary>
    public partial class InterrogationGameUI
    {
        /// <summary>
        /// Unity's Update sent on Enter (not keypad Enter) without Left Shift while the field had
        /// focus, also when the assist made it read-only. A non-editable LineEdit never emits
        /// <c>text_submitted</c>, so the key is caught here, before the field sees it.
        /// </summary>
        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter } key) return;
            if (key.ShiftPressed || InputField == null || !InputField.HasFocus()) return;
            GetViewport().SetInputAsHandled();
            OnSend();
        }

        // ── Stop / exit ──────────────────────────────────────────────────

        private void OnStopOrExit()
        {
            if (_canExit && !_isGenerating) { CloseInterrogation(); return; }
            OnStop();
        }

        private void OnStop()
        {
            _cts?.Cancel();
            _isGenerating = false;
            _chatView?.HidePending();
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
        }

        private void CloseInterrogation()
        {
            bool succeeded = _interrogationSucceeded;
            NPCProfile profile = NpcProfile;
            _cts?.Cancel();
            _isGenerating = false;
            _chatView?.HidePending();
            SetUiVisible(false);
            InterrogationClosed?.Invoke(profile, succeeded);
        }
    }
}
