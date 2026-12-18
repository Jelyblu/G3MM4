using System;
using System.Collections.Generic;
using G3MM4.Speech;

namespace G3MM4.Tests.Support
{
    /// <summary>Records what would be spoken; like the platforms, a new utterance cancels the current one.</summary>
    public sealed class FakeTextToSpeech : ITextToSpeech
    {
        public List<SpeechVoice> Voices { get; } = new();
        public List<(string Text, string Voice, int Volume, float Pitch, float Rate, int Id)> Spoken { get; } = new();
        public int StopCount { get; private set; }
        public int? CurrentId { get; private set; }

        public event Action<int> UtteranceEnded;

        public IReadOnlyList<SpeechVoice> GetVoices() => Voices;

        public void Speak(string text, string voiceId, int volume, float pitch, float rate, int utteranceId)
        {
            EndCurrent();
            Spoken.Add((text, voiceId, volume, pitch, rate, utteranceId));
            CurrentId = utteranceId;
        }

        public void Stop()
        {
            StopCount++;
            EndCurrent();
        }

        /// <summary>The voice reaches the end of the current utterance.</summary>
        public void Finish() => EndCurrent();

        /// <summary>A platform event that arrives late, for an utterance already replaced.</summary>
        public void RaiseEnded(int id) => UtteranceEnded?.Invoke(id);

        private void EndCurrent()
        {
            if (CurrentId is not int id) return;
            CurrentId = null;
            UtteranceEnded?.Invoke(id);
        }
    }
}
