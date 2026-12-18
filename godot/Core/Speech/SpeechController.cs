using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// One utterance at a time over an <see cref="ITextToSpeech"/>. <see cref="Toggle"/> is what a
    /// button does: the text being spoken stops, any other text replaces it. The end of an
    /// utterance that was already replaced is ignored, so a late "cancelled" from the platform
    /// never marks the new one as stopped.
    /// </summary>
    public sealed class SpeechController : IDisposable
    {
        private readonly ITextToSpeech _tts;
        private int _lastId;
        private int _currentId;
        private IReadOnlyList<SpeechVoice> _voices = Array.Empty<SpeechVoice>();

        public SpeechController(ITextToSpeech tts)
        {
            _tts = tts ?? throw new ArgumentNullException(nameof(tts));
            _tts.UtteranceEnded += OnUtteranceEnded;
        }

        /// <summary>The service's default rate; a synthesized voice speaks at its own stretch at this rate.</summary>
        public const float ReferenceRate = 0.9f;

        public string PreferredLocale { get; set; } = EnglishVoicePicker.DefaultLocale;
        public float Rate { get; set; } = ReferenceRate;
        public int Volume { get; set; } = 80;
        public int MaxCharacters { get; set; } = SpeechTextCleaner.DefaultMaxCharacters;

        /// <summary>The English voice of a speaker without a style; null makes the feature unavailable.</summary>
        public string VoiceId { get; private set; }
        public bool IsAvailable => VoiceId != null;

        /// <summary>The cleaned text being spoken, or null.</summary>
        public string SpeakingText { get; private set; }
        public bool IsSpeaking => SpeakingText != null;

        /// <summary>The id of the utterance speaking now, 0 when silent; a button keeps the id it started to know the voice is its own.</summary>
        public int CurrentUtterance => IsSpeaking ? _currentId : 0;

        /// <summary>Raised when the voice, or what is being spoken, changes.</summary>
        public event Action Changed;

        /// <summary>Reads the platform's voices again and picks the English one.</summary>
        public void RefreshVoice()
        {
            _voices = _tts.GetVoices() ?? Array.Empty<SpeechVoice>();
            string voice = EnglishVoicePicker.Pick(_voices, PreferredLocale);
            if (voice == null && IsSpeaking) Stop();
            VoiceId = voice;
            Changed?.Invoke();
        }

        public bool IsSpeakingText(string rawText) =>
            IsSpeaking && SpeakingText == SpeechTextCleaner.Clean(rawText, MaxCharacters);

        /// <summary>Stops <paramref name="rawText"/> if it is the one speaking, else speaks it. True when it started.</summary>
        public bool Toggle(string rawText, SpeechVoiceStyle style = null)
        {
            if (IsSpeakingText(rawText))
            {
                Stop();
                return false;
            }
            return Speak(rawText, style);
        }

        /// <summary>Speaks as <paramref name="style"/>'s speaker; null is the default voice.</summary>
        public bool Speak(string rawText, SpeechVoiceStyle style = null)
        {
            string text = SpeechTextCleaner.Clean(rawText, MaxCharacters);
            if (!IsAvailable || text.Length == 0) return false;
            style ??= SpeechVoiceStyle.Default;
            string voice = VoiceStylePicker.PickFrom(_voices, style.VoiceIdsFor(_tts.Kind), PreferredLocale) ?? VoiceId;
            _currentId = ++_lastId;
            SpeakingText = text;
            _tts.Speak(new SpeechRequest(text, voice, Math.Clamp(Volume, 0, 100), style.Pitch,
                Math.Clamp(Rate * style.RateScale, 0.1f, 10f), _currentId, style.Synth, SynthStretch(style.Synth)));
            Changed?.Invoke();
            return true;
        }

        public void Stop()
        {
            if (!IsSpeaking) return;
            _currentId = 0;
            SpeakingText = null;
            _tts.Stop();
            Changed?.Invoke();
        }

        /// <summary>The speaker's stretch at the reference rate; a slower service rate stretches every speaker alike.</summary>
        public float SynthStretch(SynthVoiceSettings synth)
        {
            float rate = float.IsFinite(Rate) && Rate > 0f ? Rate : ReferenceRate;
            return Math.Clamp((synth ?? SynthVoiceSettings.Default).DurationStretch * ReferenceRate / rate,
                SynthVoiceSettings.MinStretch, SynthVoiceSettings.MaxStretch);
        }

        public void Dispose() => _tts.UtteranceEnded -= OnUtteranceEnded;

        private void OnUtteranceEnded(int id)
        {
            if (id != _currentId || !IsSpeaking) return;
            _currentId = 0;
            SpeakingText = null;
            Changed?.Invoke();
        }
    }
}
