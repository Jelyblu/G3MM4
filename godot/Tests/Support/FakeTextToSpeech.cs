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

        public SpeechEngineKind Kind { get; set; } = SpeechEngineKind.OsVoices;
        public List<SpeechRequest> Requests { get; } = new();

        public IReadOnlyList<SpeechVoice> GetVoices() => Voices;

        public void Speak(SpeechRequest r)
        {
            EndCurrent();
            Requests.Add(r);
            Spoken.Add((r.Text, r.VoiceId, r.Volume, r.Pitch, r.Rate, r.UtteranceId));
            CurrentId = r.UtteranceId;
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
