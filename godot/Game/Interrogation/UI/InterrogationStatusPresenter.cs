using G3MM4.Interrogation;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Renders the status label, send/stop button labels and interactability
    /// based on engine state and the current encounter flags. Owned by
    /// <see cref="InterrogationGameUI"/>; the text itself is
    /// <see cref="InterrogationStatusText"/> in Core.
    /// </summary>
    public sealed class InterrogationStatusPresenter
    {
        public sealed class Refs
        {
            public Label StatusLabel;
            public BaseButton SendButton;
            public BaseButton StopButton;
            public Label StopButtonLabel;
            public LineEdit InputField;
        }

        private readonly Refs _refs;

        public InterrogationStatusPresenter(Refs refs)
        {
            _refs = refs;
        }

        public void RefreshStatusLabel(string text)
        {
            if (_refs.StatusLabel != null) _refs.StatusLabel.Text = text;
        }

        public void UpdateSendStopButtons(bool generating, bool canExit)
        {
            if (_refs.SendButton != null) _refs.SendButton.Visible = !generating;
            if (_refs.StopButton != null)
            {
                _refs.StopButton.Visible = generating || canExit;
                if (_refs.StopButtonLabel != null)
                    _refs.StopButtonLabel.Text = InterrogationStatusText.StopButtonLabel(generating);
            }
        }

        /// <summary>
        /// uGUI kept "interactable" and the assist's "readOnly" as two flags on
        /// the input; LineEdit has only <c>Editable</c>, so both are combined here.
        /// </summary>
        public void RefreshInteractionState(bool isGenerating, bool interrogationFailed, bool inputReadOnly)
        {
            bool canSend = !isGenerating && !interrogationFailed;
            if (_refs.SendButton != null && _refs.SendButton.Visible)
                _refs.SendButton.Disabled = !canSend;
            if (_refs.InputField != null) _refs.InputField.Editable = canSend && !inputReadOnly;
        }

        public void SetStatusText(string text)
        {
            if (_refs.StatusLabel != null) _refs.StatusLabel.Text = text;
        }
    }
}
