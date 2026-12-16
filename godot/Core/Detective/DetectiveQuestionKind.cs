namespace G3MM4.Detective
{
    /// <summary>
    /// What the player is asking Marius through the communicator. The kind
    /// changes the instruction block of the prompt, not the persona.
    /// </summary>
    public enum DetectiveQuestionKind
    {
        NextStep,
        Vocabulary,
        Grammar,
        Free
    }
}
