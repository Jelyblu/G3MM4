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

        public SpeechEngineKind Kind => SpeechEngineKind.OsVoices;

        public IReadOnlyList<SpeechVoice> GetVoices() => Voices;

        public void Speak(SpeechRequest r)
        {
            EndCurrent();
            Spoken.Add((r.Text, r.VoiceId, r.Pitch, r.Rate));
            _current = r.UtteranceId;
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
