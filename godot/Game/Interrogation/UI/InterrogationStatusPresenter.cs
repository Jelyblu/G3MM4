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

        /// <summary>uGUI's default ColorTint "disabled" colour, multiplied into the field's Image.</summary>
        private static readonly Color DisabledTint = new Color(0.7843f, 0.7843f, 0.7843f, 0.502f);

        private readonly Refs _refs;
        private readonly StyleBox _readOnlyStyle;
        private readonly StyleBox _disabledStyle;

        public InterrogationStatusPresenter(Refs refs)
        {
            _refs = refs;
            if (_refs.InputField == null) return;
            _readOnlyStyle = _refs.InputField.GetThemeStylebox("read_only");
            // Only a drawn background fades; the styled UI's field has no Image (StyleBoxEmpty).
            if (_refs.InputField.GetThemeStylebox("normal") is StyleBoxFlat normal)
            {
                var disabled = (StyleBoxFlat)normal.Duplicate();
                disabled.BgColor = normal.BgColor * DisabledTint;
                _disabledStyle = disabled;
            }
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
            if (_refs.InputField == null) return;
            _refs.InputField.Editable = canSend && !inputReadOnly;
            // uGUI faded a non-interactable field; a read-only one (Easy/Medium) kept its look.
            StyleBox look = !canSend && _disabledStyle != null ? _disabledStyle : _readOnlyStyle;
            if (look != null && _refs.InputField.GetThemeStylebox("read_only") != look)
                _refs.InputField.AddThemeStyleboxOverride("read_only", look);
        }

        public void SetStatusText(string text)
        {
            if (_refs.StatusLabel != null) _refs.StatusLabel.Text = text;
        }
    }
}
