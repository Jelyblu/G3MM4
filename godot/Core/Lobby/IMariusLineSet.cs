using System.Collections.Generic;

namespace G3MM4.Lobby
{
    /// <summary>
    /// What Marius says when G3MM4 walks into the Lobby, by situation. Lines
    /// are detective comms, so they are Spanish (GDD §3). One is picked at random.
    /// </summary>
    public interface IMariusLineSet
    {
        /// <summary>No case started yet.</summary>
        IReadOnlyList<string> FirstVisit { get; }
        /// <summary>The last case entered is still open.</summary>
        IReadOnlyList<string> CaseInProgress { get; }
        /// <summary>At least one case closed and more waiting.</summary>
        IReadOnlyList<string> AfterCase { get; }
        /// <summary>Every registered case is closed.</summary>
        IReadOnlyList<string> AllCasesDone { get; }
    }
}
