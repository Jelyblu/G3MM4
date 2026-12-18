namespace G3MM4.Translation
{
    /// <summary>
    /// Narrative theme of a translation puzzle. It lives in Core so the prompt
    /// builder and parser stay engine-free. Scenes store the index: keep the order.
    /// </summary>
    public enum TranslationTopicTag { Corporate, Street, Technical, Medical, Military }

    /// <summary>Scenes store the index: keep the order.</summary>
    public enum TranslationDifficulty { Easy, Medium, Hard }
}
