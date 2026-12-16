using System.Collections.Generic;

namespace G3MM4.Lobby
{
    /// <summary>
    /// The cases the player can enter from the Lobby. Order only controls
    /// display order; unlock rules live on each case's prerequisites and are
    /// evaluated by <see cref="LobbyCaseRules"/>.
    /// </summary>
    public interface ILobbyCaseRegistry
    {
        IReadOnlyList<LobbyCaseEntry> Cases { get; }
    }
}
