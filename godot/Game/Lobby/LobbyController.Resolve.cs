using Godot;

namespace G3MM4.Game.Lobby
{
    // The only way game code reaches the lobby. See "Dependencias" in documentacion/Systems/lobby.md.
    public partial class LobbyController
    {
        private static bool s_warnedMissing;

        /// <summary>The autoload, for the headless test drivers in <c>Diagnostics/</c> only.</summary>
        internal static LobbyController RunningForDiagnostics => Active;

        private static LobbyController Active =>
            s_active != null && IsInstanceValid(s_active) ? s_active : null;

        /// <summary>
        /// The lobby <paramref name="from"/> should use. The controller is the autoload
        /// <c>/root/LobbyController</c>, which no scene contains and so none can wire; every
        /// consumer goes through here instead. Warns once if the autoload is missing.
        /// </summary>
        public static LobbyController Resolve(Node from)
        {
            var lobby = Active;
            if (lobby == null && from != null && !s_warnedMissing)
            {
                s_warnedMissing = true;
                GD.PushWarning($"[LobbyController] '{from.Name}' ({from.GetType().Name}) found no LobbyController autoload.");
            }
            return lobby;
        }
    }
}
