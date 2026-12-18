namespace G3MM4.Speech
{
    /// <summary>
    /// Which engine speaks: the game's synthesizer when it is wanted and has an English voice
    /// (its native library loaded on this platform), else the OS voices, so «Escuchar» keeps
    /// working where the library is missing (Windows, macOS, a checkout that did not build it).
    /// </summary>
    public static class SpeechEngineChoice
    {
        public static SpeechEngineKind Pick(bool preferSynthesizer, ISpeechSynthesizer synthesizer) =>
            preferSynthesizer && synthesizer != null && EnglishVoicePicker.Pick(synthesizer.GetVoices()) != null
                ? SpeechEngineKind.Synthesizer
                : SpeechEngineKind.OsVoices;
    }
}
