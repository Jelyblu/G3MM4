using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// The platform's speech output (the OS voices in the game, a fake in the checks). A new
    /// <see cref="Speak"/> interrupts the current utterance, and every utterance, finished or cut
    /// short, ends with exactly one <see cref="UtteranceEnded"/> raised on the main thread.
    /// </summary>
    public interface ITextToSpeech
    {
        IReadOnlyList<SpeechVoice> GetVoices();

        /// <param name="volume">0–100.</param>
        /// <param name="pitch">0.5–2, 1 is the voice's own pitch.</param>
        /// <param name="rate">1 is the platform's normal speed.</param>
        void Speak(string text, string voiceId, int volume, float pitch, float rate, int utteranceId);

        void Stop();

        event Action<int> UtteranceEnded;
    }
}
