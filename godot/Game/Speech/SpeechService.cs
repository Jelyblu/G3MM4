using G3MM4.Game.Shared;
using G3MM4.Game.Speech.Data;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// Reads the game's English world text aloud, with Flite where its library is there and the OS
    /// voices elsewhere (SpeechService.Engine.cs): the autoload
    /// res://Scenes/System/SpeechService.tscn, reached only through <see cref="Resolve"/>. Engine-wide
    /// like OnDeviceModel because there is one voice output: a new line stops the last one, in any
    /// scene. The rules live in Core (<see cref="SpeechController"/>); buttons are
    /// <see cref="UI.SpeakTextButton"/>. Unavailable (no English voice, or <see cref="Enabled"/>
    /// off) means no button anywhere. Not a [GlobalClass]: a global class may not share the autoload's name.
    /// </summary>
    public partial class SpeechService : Node
    {
        private static SpeechService s_active;

        private bool _enabled = true;
        private float _rate = 0.9f;
        private int _volume = 80;

        /// <summary>The global switch for the «Escuchar» buttons; turning it off silences the voice and hides them.</summary>
        [Export]
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (!value) _controller?.Stop();
                Changed?.Invoke();
            }
        }

        /// <summary>1 is the platform's normal speed; a learner follows a little slower better.</summary>
        [Export(PropertyHint.Range, "0.5,1.5,0.05")]
        public float Rate
        {
            get => _rate;
            set { _rate = value; if (_controller != null) _controller.Rate = value; }
        }

        [Export(PropertyHint.Range, "0,100,1")]
        public int Volume
        {
            get => _volume;
            set { _volume = value; if (_controller != null) _controller.Volume = value; }
        }

        /// <summary>en-US or en-GB; any other English voice is the fallback.</summary>
        [Export] public string PreferredLocale { get; set; } = EnglishVoicePicker.DefaultLocale;
        [Export] public int MaxCharacters { get; set; } = SpeechTextCleaner.DefaultMaxCharacters;

        /// <summary>
        /// Seconds after start to ask for the voices again while there is none: Android's engine
        /// binds asynchronously and answers empty at first. Few and spaced, because each call on a
        /// voiceless engine blocks the main thread for a while.
        /// </summary>
        [Export] public float[] VoiceRetrySeconds { get; set; } = { 1f, 3f, 8f };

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

        /// <summary>The utterance speaking now, 0 when silent.</summary>
        public int CurrentUtterance => _controller?.CurrentUtterance ?? 0;

        /// <summary>
        /// Speaks <paramref name="text"/> in <paramref name="voice"/> (null: the default voice), replacing
        /// whatever was speaking. Its utterance id, or 0 if nothing was said.
        /// </summary>
        public int Speak(string text, VoiceProfile voice = null) =>
            IsAvailable && _controller.Speak(text, VoiceProfile.StyleOf(voice ?? DefaultVoice)) ? _controller.CurrentUtterance : 0;

        public void Stop() => _controller?.Stop();

        /// <summary>Diagnostics only: speak through <paramref name="fake"/> instead of the game's engine.</summary>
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
            if (s_active != this) return;
            RequiredWire.Check(this, VoicePlayer, nameof(VoicePlayer));
            UseEngine(UseFlite ? FliteSynthesizer.Shared : null);
        }

        public override void _Notification(int what)
        {
            if (s_active != this) return;
            // A voice may have been installed, or the engine changed, while the game was away.
            if (what == NotificationApplicationResumed && _tts is DisplayServerSpeech) Refresh();
            if (what != NotificationPredelete) return;
            Release();
            s_active = null;
        }

        private async void RetryVoices(ITextToSpeech tts)
        {
            foreach (float at in VoiceRetrySeconds ?? System.Array.Empty<float>())
            {
                double wait = at - Time.GetTicksMsec() / 1000.0;
                if (wait > 0) await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
                if (!IsInstanceValid(this) || _tts != tts || _controller.IsAvailable) return;
                Refresh();
            }
        }

        private void UseEngine(ISpeechSynthesizer synth)
        {
            if (SpeechEngineChoice.Pick(UseFlite, synth) == SpeechEngineKind.Synthesizer)
            {
                var output = new AudioPlayerOutput(VoicePlayer, DefaultBus);
                Use(new SynthesizedSpeech(synth, output, Post, DefaultBus,
                    ex => GD.PushWarning($"[G3MM4 Speech] Flite failed to synthesize a line: {ex?.Message}")));
                _output = output;
                return;
            }
            var tts = new DisplayServerSpeech();
            Use(tts);
            if (DisplayServerSpeech.IsSupported) RetryVoices(tts);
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
            _output?.Dispose();
            _output = null;
            _controller = null;
            _tts = null;
        }

        private void OnControllerChanged() => Changed?.Invoke();
    }
}
