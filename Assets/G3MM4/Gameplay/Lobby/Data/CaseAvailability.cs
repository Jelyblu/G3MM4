namespace G3MM4.Gameplay.Lobby.Data
{
    /// <summary>
    /// Availability of a case in the Lobby.
    /// Drives status labels, button copy, and lock-state rendering.
    /// </summary>
    public enum CaseAvailability
    {
        /// <summary>Prerequisite cases not yet completed. Not selectable.</summary>
        Locked = 0,

        /// <summary>Unlocked, not yet started (or completed and being replayed fresh).</summary>
        Available = 1,

        /// <summary>Currently the active case (player entered but didn't finish).</summary>
        InProgress = 2,

        /// <summary>Player finished this case at least once.</summary>
        Completed = 3
    }
}
