namespace G3MM4.Interrogation
{
    /// <summary>A collectible grammar token the player can use as a hint in an interrogation.</summary>
    public interface IHelpToken
    {
        /// <summary>The English word or phrase.</summary>
        string Word { get; }
        HelpTokenType TokenType { get; }
        /// <summary>Short usage hint shown in the UI.</summary>
        string Description { get; }
    }
}
