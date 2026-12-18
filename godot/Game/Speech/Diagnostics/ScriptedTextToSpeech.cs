using System;
using System.Collections.Generic;
using G3MM4.Speech;

namespace G3MM4.Game.Speech.Diagnostics
{
    /// <summary>A speaker with no sound for <see cref="SpeechCheck"/>: records each utterance; like the platforms, a new one cancels the last.</summary>
    public sealed class ScriptedTextToSpeech : ITextToSpeech
    {
        public List<SpeechVoice> Voices { get; } = new();
        public List<(string Text, string Voice, float Pitch, float Rate)> Spoken { get; } = new();
        public int StopCount { get; private set; }

        private int? _current;

        public event Action<int> UtteranceEnded;

        public IReadOnlyList<SpeechVoice> GetVoices() => Voices;

        public void Speak(string text, string voiceId, int volume, float pitch, float rate, int utteranceId)
        {
            EndCurrent();
            Spoken.Add((text, voiceId, pitch, rate));
            _current = utteranceId;
        }

        public void Stop()
        {
            StopCount++;
            EndCurrent();
        }

        /// <summary>The voice reaches the end of the line.</summary>
        public void Finish() => EndCurrent();

        private void EndCurrent()
        {
            if (_current is not int id) return;
            _current = null;
            UtteranceEnded?.Invoke(id);
        }
    }
}
