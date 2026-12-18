using G3MM4.Game.Speech.Data;
using Godot;

namespace G3MM4.Game.Speech.UI
{
    /// <summary>
    /// The «Escuchar» button of an English text (instanced from Scenes/UI/SpeakButton.tscn): reads
    /// <see cref="Source"/> aloud through <see cref="SpeechService"/>, and while that text speaks it
    /// reads «Detener» and stops it. Put on world labels by the TranslatableTextBinder (shown on
    /// hover, like «Traducir»), or placed in a scene with <see cref="ShowOnHover"/> off. Hidden
    /// whenever speech is unavailable.
    /// </summary>
    [GlobalClass]
    public partial class SpeakTextButton : Button
    {
        public const string ButtonName = "SpeakButton";

        /// <summary>The text to read; empty means the parent label.</summary>
        [Export] public Control Source { get; set; }
        /// <summary>On: shown while the pointer is over the text. Off: shown while there is text to read.</summary>
        [Export] public bool ShowOnHover { get; set; } = true;
        /// <summary>Who says the text; empty means the voice tagged on the source (<see cref="SpeakerVoice"/>), else the default voice.</summary>
        [Export] public VoiceProfile Voice { get; set; }
        [Export] public Label Caption { get; set; }
        [Export] public string ListenText { get; set; } = "Escuchar";
        [Export] public string StopText { get; set; } = "Detener";

        private SpeechService _speech;
        private Control _source;
        private bool _hovered;
        private bool _allowed = true;
        private int _utterance;

        /// <summary>False hides it, e.g. when the text is not English.</summary>
        public bool Allowed
        {
            get => _allowed;
            set { _allowed = value; Refresh(); }
        }

        /// <summary>True while this button's text is the one speaking.</summary>
        public bool IsSpeakingThis => _utterance != 0 && _speech != null && IsInstanceValid(_speech) && _speech.CurrentUtterance == _utterance;

        public static string TextOf(Control label) => label switch
        {
            Label l => l.Text,
            RichTextLabel r => r.GetParsedText(),
            _ => ""
        };

        public override void _EnterTree()
        {
            _source = Source ?? GetParent() as Control;
            _speech = SpeechService.Resolve(this);
            Pressed += OnPressed;
            MouseExited += OnPointerExit;
            if (_speech != null) _speech.Changed += Refresh;
            if (_source != null) _source.VisibilityChanged += OnSourceVisibilityChanged;
            if (_source != null && ShowOnHover)
            {
                // So the label receives hover too.
                if (_source.MouseFilter == MouseFilterEnum.Ignore) _source.MouseFilter = MouseFilterEnum.Pass;
                _source.MouseEntered += OnPointerEnter;
                _source.MouseExited += OnPointerExit;
            }
            Refresh();
        }

        public override void _ExitTree()
        {
            Pressed -= OnPressed;
            MouseExited -= OnPointerExit;
            if (_speech != null && IsInstanceValid(_speech))
            {
                _speech.Changed -= Refresh;
                // The line leaves with its text: a voice reading a closed bubble reads nothing on screen.
                if (IsSpeakingThis) _speech.Stop();
            }
            if (_source != null && IsInstanceValid(_source)) _source.VisibilityChanged -= OnSourceVisibilityChanged;
            if (_source != null && IsInstanceValid(_source) && ShowOnHover)
            {
                _source.MouseEntered -= OnPointerEnter;
                _source.MouseExited -= OnPointerExit;
            }
        }

        /// <summary>Stops the voice if it is reading this button's text (a panel closing over it).</summary>
        public void StopIfSpeaking()
        {
            if (IsSpeakingThis) _speech.Stop();
        }

        // Panels close by hiding (the interrogation, the inspection card): the voice goes with the text.
        private void OnSourceVisibilityChanged()
        {
            if (_source != null && IsInstanceValid(_source) && !_source.IsVisibleInTree()) StopIfSpeaking();
        }

        private void OnPointerEnter()
        {
            _hovered = true;
            Refresh();
        }

        // Moving from the label onto this button is not leaving it.
        private void OnPointerExit()
        {
            Vector2 mouse = GetGlobalMousePosition();
            _hovered = (_source != null && _source.GetGlobalRect().HasPoint(mouse)) || (Visible && GetGlobalRect().HasPoint(mouse));
            Refresh();
        }

        private void OnPressed()
        {
            if (_speech == null || !IsInstanceValid(_speech) || _source == null || !IsInstanceValid(_source)) return;
            if (IsSpeakingThis) _speech.Stop();
            else
            {
                // The id is known only after Speak returns, so the Changed it raised saw the old one.
                _utterance = _speech.Speak(TextOf(_source), Voice ?? SpeakerVoice.Of(_source));
                Refresh();
            }
        }

        private void Refresh()
        {
            if (!IsInstanceValid(this)) return;
            bool available = _speech != null && IsInstanceValid(_speech) && _speech.IsAvailable;
            bool hasText = _source != null && IsInstanceValid(_source) && !string.IsNullOrWhiteSpace(TextOf(_source));
            bool speaking = available && hasText && IsSpeakingThis;
            Visible = available && _allowed && hasText && (!ShowOnHover || _hovered || speaking);
            if (Caption != null && IsInstanceValid(Caption)) Caption.Text = speaking ? StopText : ListenText;
        }
    }
}
