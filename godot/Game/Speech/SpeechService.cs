using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// Reads the game's English world text aloud with the OS voices: the autoload
    /// res://Scenes/System/SpeechService.tscn, reached only through <see cref="Resolve"/>. Engine-wide
    /// like OnDeviceModel because there is one voice output: a new line stops the last one, in any
    /// scene. The rules live in Core (<see cref="SpeechController"/>); buttons are
    /// <see cref="UI.SpeakTextButton"/>. Unavailable (no English voice, or <see cref="Enabled"/>
    /// off) means no button anywhere. Not a [GlobalClass]: a global class may not share the autoload's name.
    /// </summary>
    public partial class SpeechService : Node
    {
        private static SpeechService s_active;

        /// <summary>The global switch for the «Escuchar» buttons.</summary>
        [Export] public bool Enabled { get; set; } = true;
        /// <summary>1 is the platform's normal speed; a learner follows a little slower better.</summary>
        [Export(PropertyHint.Range, "0.5,1.5,0.05")] public float Rate { get; set; } = 0.9f;
        [Export(PropertyHint.Range, "0,100,1")] public int Volume { get; set; } = 80;
        /// <summary>en-US or en-GB; any other English voice is the fallback.</summary>
        [Export] public string PreferredLocale { get; set; } = EnglishVoicePicker.DefaultLocale;
        [Export] public int MaxCharacters { get; set; } = SpeechTextCleaner.DefaultMaxCharacters;

        private SpeechController _controller;
        private ITextToSpeech _tts;

        /// <summary>Raised when availability or what is being spoken changes.</summary>
        public event System.Action Changed;

        /// <summary>The autoload, or null (a scene run without it).</summary>
        public static SpeechService Resolve(Node from) =>
            s_active != null && IsInstanceValid(s_active) ? s_active : null;

        public bool IsAvailable => Enabled && _controller != null && _controller.IsAvailable;
        public bool IsSpeaking => _controller?.IsSpeaking == true;
        public string SpeakingText => _controller?.SpeakingText;

        public bool IsSpeakingText(string text) => _controller?.IsSpeakingText(text) == true;

        /// <summary>The button's tap: stops <paramref name="text"/> if it is speaking, else speaks it.</summary>
        public void Toggle(string text)
        {
            if (IsAvailable) _controller.Toggle(text);
        }

        public void Stop() => _controller?.Stop();

        /// <summary>Diagnostics only: speak through <paramref name="fake"/> instead of the OS voices.</summary>
        public void UseForDiagnostics(ITextToSpeech fake) => Use(fake);

        /// <summary>Picks the voice again: after a TTS engine or voice was installed, or <see cref="Enabled"/> changed.</summary>
        public void Refresh() => _controller?.RefreshVoice();

        public override void _EnterTree()
        {
            if (Resolve(this) != null && s_active != this)
            {
                QueueFree();
                return;
            }
            s_active = this;
        }

        public override void _Ready()
        {
            if (s_active == this) Use(new DisplayServerSpeech());
        }

        public override void _Notification(int what)
        {
            if (what != NotificationPredelete || s_active != this) return;
            Release();
            s_active = null;
        }

        private void Use(ITextToSpeech tts)
        {
            Release();
            _tts = tts;
            _controller = new SpeechController(tts)
            {
                PreferredLocale = PreferredLocale,
                Rate = Rate,
                Volume = Volume,
                MaxCharacters = MaxCharacters,
            };
            _controller.Changed += OnControllerChanged;
            _controller.RefreshVoice();
        }

        private void Release()
        {
            if (_controller == null) return;
            _controller.Stop();
            _controller.Changed -= OnControllerChanged;
            _controller.Dispose();
            (_tts as System.IDisposable)?.Dispose();
            _controller = null;
            _tts = null;
        }

        private void OnControllerChanged() => Changed?.Invoke();
    }
}
