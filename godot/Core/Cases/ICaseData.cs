using System.Collections.Generic;
using G3MM4.Interrogation;
using G3MM4.Shards;

namespace G3MM4.Cases
{
    /// <summary>
    /// Editable case definition, implemented by the <c>CaseData</c> resource.
    /// The cover art is a Godot texture and lives only on the resource.
    /// </summary>
    public interface ICaseData
    {
        string CaseId { get; }
        string Title { get; }
        CaseDifficulty Difficulty { get; }
        string LocationId { get; }
        string FactionTag { get; }
        string Briefing { get; }
        /// <summary>Briefing as Marius tells it through the communicator (Spanish). Empty = use the English one.</summary>
        string BriefingSpanish { get; }
        /// <summary>See <see cref="CaseBriefing.ForCommunicator"/>.</summary>
        string BriefingForCommunicator { get; }
        string Truth { get; }
        /// <summary>
        /// Cases that must be completed first. A null entry is a broken
        /// reference and locks the case (see <see cref="G3MM4.Lobby.LobbyCaseRules"/>).
        /// </summary>
        IReadOnlyList<ICaseData> Prerequisites { get; }
        string WorldSceneName { get; }
        IReadOnlyList<IRuneShard> AvailableShards { get; }
        IReadOnlyList<IRuneShard> RequiredShards { get; }
        IReadOnlyList<INpcProfile> Npcs { get; }
        IReadOnlyList<CaseObjective> Objectives { get; }
        IReadOnlyList<CaseEnding> Endings { get; }
        /// <summary>Hook shown in the Lobby while the case is locked. No spoilers.</summary>
        string LockedTeaser { get; }
    }
}
