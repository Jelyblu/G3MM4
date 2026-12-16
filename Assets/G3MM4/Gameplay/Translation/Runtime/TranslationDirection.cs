namespace G3MM4.Gameplay.Translation.Runtime
{
    /// <summary>Which way the decoder translates: the world's English into G3MM4's Spanish, or back.</summary>
    public enum TranslationDirection
    {
        /// <summary>Intercepted English; the player assembles Spanish.</summary>
        EnglishToSpanish = 0,
        /// <summary>G3MM4's Spanish thought; the player assembles English to say it.</summary>
        SpanishToEnglish = 1
    }
}
