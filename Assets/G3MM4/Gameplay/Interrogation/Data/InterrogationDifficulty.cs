namespace G3MM4.Gameplay.Interrogation.Data
{
    /// <summary>
    /// How much help the player gets to build each line in an interrogation.
    /// Chosen once in the Lobby and applied to every case. Explicit values
    /// because the save file stores the number.
    /// </summary>
    public enum InterrogationDifficulty
    {
        /// <summary>Pick one of three lines the model proposes (one good, two flawed).</summary>
        Easy = 0,
        /// <summary>Build the line by clicking words from a bank.</summary>
        Medium = 1,
        /// <summary>Free typing, no help.</summary>
        Hard = 2
    }
}
