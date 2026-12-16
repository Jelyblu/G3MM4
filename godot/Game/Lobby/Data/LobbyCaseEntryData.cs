using G3MM4.Game.Cases;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>Stores one <see cref="LobbyCaseEntry"/> inside a <see cref="LobbyCaseRegistry"/>.</summary>
    [GlobalClass]
    public partial class LobbyCaseEntryData : Resource
    {
        [Export] public CaseData CaseData { get; set; }
        /// <summary>If true, the case is always selectable regardless of its prerequisites.</summary>
        [Export] public bool AlwaysAvailable { get; set; }

        public LobbyCaseEntry ToEntry() => new LobbyCaseEntry(CaseData, AlwaysAvailable);
    }
}
