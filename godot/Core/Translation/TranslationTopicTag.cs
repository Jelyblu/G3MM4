namespace G3MM4.Translation
{
    /// <summary>
    /// Narrative theme of a translation puzzle. Unity nested it in
    /// <c>TranslationGameUI.TopicTag</c>; it lives in Core so the prompt
    /// builder and parser stay engine-free. Same members, same order.
    /// </summary>
    public enum TranslationTopicTag { Corporate, Street, Technical, Medical, Military }

    /// <summary>Unity's <c>TranslationGameUI.Difficulty</c>; see <see cref="TranslationTopicTag"/>.</summary>
    public enum TranslationDifficulty { Easy, Medium, Hard }
}
