namespace G3MM4.Speech
{
    /// <summary>One voice the platform offers: its id for speaking, a display name and its language (e.g. "en_US").</summary>
    public readonly struct SpeechVoice
    {
        public SpeechVoice(string id, string name, string language)
        {
            Id = id ?? "";
            Name = name ?? "";
            Language = language ?? "";
        }

        public string Id { get; }
        public string Name { get; }
        public string Language { get; }
    }
}
