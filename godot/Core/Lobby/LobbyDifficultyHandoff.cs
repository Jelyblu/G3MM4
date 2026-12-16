using G3MM4.Interrogation;

namespace G3MM4.Lobby
{
    /// <summary>
    /// What <c>LobbyController.EnterCase</c> hands to the case scene before loading it:
    /// the saved interrogation difficulty goes into <see cref="InterrogationDifficultySession"/>,
    /// where the case's interrogation assist reads it. Unity set it before trying to load the
    /// scene, so a refused load still leaves the session set; the port keeps that order.
    /// </summary>
    public static class LobbyDifficultyHandoff
    {
        public static void Apply(LobbyState state)
        {
            if (state == null) return;
            InterrogationDifficultySession.Set(state.interrogationDifficulty);
        }
    }
}
