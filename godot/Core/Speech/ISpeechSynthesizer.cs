using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// Turns text into audio inside the game (Flite). <see cref="Synthesize"/> runs off the main
    /// thread and may be slow; implementations serialize their own calls.
    /// </summary>
    public interface ISpeechSynthesizer
    {
        /// <summary>The built-in voices; empty when the synthesizer could not start.</summary>
        IReadOnlyList<SpeechVoice> GetVoices();

        /// <param name="pitchHz">Mean pitch; 0 keeps the voice's own.</param>
        /// <param name="durationStretch">Above 1 is slower.</param>
        /// <returns>The audio, or null when it produced none.</returns>
        PcmClip Synthesize(string text, string voice, float pitchHz, float durationStretch);
    }

    /// <summary>Plays synthesized audio on a speaker's bus; one clip at a time.</summary>
    public interface IPcmOutput
    {
        /// <param name="volume">0–100.</param>
        void Play(PcmClip clip, string bus, int volume, int utteranceId);

        void Stop();

        /// <summary>The clip of this utterance played to its end; raised on the main thread.</summary>
        event System.Action<int> Finished;
    }
}
