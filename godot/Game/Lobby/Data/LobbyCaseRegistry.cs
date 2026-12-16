using System.Collections.Generic;
using System.Linq;
using G3MM4.Cases;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// The cases the player can enter from the Lobby. Array order only
    /// controls display order; unlock rules are each case's prerequisites,
    /// evaluated by <see cref="LobbyCaseRules"/>.
    /// </summary>
    [GlobalClass]
    public partial class LobbyCaseRegistry : Resource, ILobbyCaseRegistry
    {
        [Export] public Godot.Collections.Array<LobbyCaseEntryData> Cases { get; set; } = new();

        IReadOnlyList<LobbyCaseEntry> ILobbyCaseRegistry.Cases =>
            Cases?.Select(e => e != null ? e.ToEntry() : default).ToArray() ?? System.Array.Empty<LobbyCaseEntry>();

        private ILobbyCaseRegistry Rules => this;

        public LobbyCaseEntry Find(string caseId) => Rules.Find(caseId);
        public bool IsAvailable(string caseId, LobbyState state) => Rules.IsAvailable(caseId, state);
        public CaseAvailability Evaluate(ICaseData caseData, LobbyState state, string currentCaseId) =>
            Rules.Evaluate(caseData, state, currentCaseId);
        public string DescribeMissingPrerequisites(ICaseData caseData, LobbyState state) =>
            Rules.DescribeMissingPrerequisites(caseData, state);
    }
}
