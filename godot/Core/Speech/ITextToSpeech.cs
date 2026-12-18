using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// The game's speech output: the OS voices, the Flite synthesizer, or a fake in the checks. A
    /// new <see cref="Speak"/> interrupts the current utterance, and every utterance, finished or
    /// cut short, ends with exactly one <see cref="UtteranceEnded"/> raised on the main thread.
    /// </summary>
    public interface ITextToSpeech
    {
        /// <summary>Decides which of a speaker's settings apply: OS voice ids and pitch, or the synthesizer's.</summary>
        SpeechEngineKind Kind { get; }

        IReadOnlyList<SpeechVoice> GetVoices();

        void Speak(SpeechRequest request);

        void Stop();

        event Action<int> UtteranceEnded;
    }
}
