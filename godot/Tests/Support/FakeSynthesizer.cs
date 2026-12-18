using System.Collections.Generic;
using G3MM4.Speech;

namespace G3MM4.Tests.Support
{
    /// <summary>A synthesizer with fixed voices; each line becomes one sample per character, or nothing when <see cref="Silent"/>.</summary>
    public sealed class FakeSynthesizer : ISpeechSynthesizer
    {
        public List<SpeechVoice> Voices { get; } = new();
        public List<(string Text, string Voice, float PitchHz, float Stretch)> Calls { get; } = new();
        public bool Silent { get; set; }

        public IReadOnlyList<SpeechVoice> GetVoices() => Voices;

        public PcmClip Synthesize(string text, string voice, float pitchHz, float durationStretch)
        {
            lock (Calls) Calls.Add((text, voice, pitchHz, durationStretch));
            return Silent ? null : new PcmClip(new short[text.Length], 16000);
        }
    }

    /// <summary>Records what would play; <see cref="Finish"/> is the clip reaching its end.</summary>
    public sealed class FakePcmOutput : IPcmOutput
    {
        public List<(PcmClip Clip, string Bus, int Volume, int Id)> Played { get; } = new();
        public int StopCount { get; private set; }

        public event System.Action<int> Finished;

        public void Play(PcmClip clip, string bus, int volume, int utteranceId) => Played.Add((clip, bus, volume, utteranceId));

        public void Stop() => StopCount++;

        public void Finish() => Finished?.Invoke(Played[^1].Id);
    }
}
