namespace G3MM4.Translation
{
    /// <summary>
    /// Narrative theme of a translation puzzle. It lives in Core so the prompt
    /// builder and parser stay engine-free.
    /// </summary>
    public enum TranslationTopicTag { Corporate, Street, Technical, Medical, Military }

    public enum TranslationDifficulty { Easy, Medium, Hard }
}
