using System.Collections.Generic;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// What Marius says when G3MM4 walks into the Lobby, by situation. Lines
    /// are detective comms, so they are Spanish (GDD §3).
    /// </summary>
    [GlobalClass]
    public partial class MariusLineSet : Resource, IMariusLineSet
    {
        /// <summary>No case started yet.</summary>
        [Export] public string[] FirstVisit { get; set; } = System.Array.Empty<string>();
        /// <summary>The last case entered is still open.</summary>
        [Export] public string[] CaseInProgress { get; set; } = System.Array.Empty<string>();
        /// <summary>At least one case closed and more waiting.</summary>
        [Export] public string[] AfterCase { get; set; } = System.Array.Empty<string>();
        /// <summary>Every registered case is closed.</summary>
        [Export] public string[] AllCasesDone { get; set; } = System.Array.Empty<string>();

        IReadOnlyList<string> IMariusLineSet.FirstVisit => FirstVisit;
        IReadOnlyList<string> IMariusLineSet.CaseInProgress => CaseInProgress;
        IReadOnlyList<string> IMariusLineSet.AfterCase => AfterCase;
        IReadOnlyList<string> IMariusLineSet.AllCasesDone => AllCasesDone;
    }
}
