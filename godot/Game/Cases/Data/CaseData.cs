using System.Collections.Generic;
using System.Linq;
using G3MM4.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Shards;
using G3MM4.Interrogation;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>Editable case definition: the entry point of a complete mission flow.</summary>
    [GlobalClass]
    public partial class CaseData : Resource, ICaseData
    {
        [ExportGroup("Identity")]
        [Export] public string CaseId { get; set; } = "";
        [Export] public string Title { get; set; } = "";
        [Export] public CaseDifficulty Difficulty { get; set; } = CaseDifficulty.Tutorial;
        [Export] public string LocationId { get; set; } = "";
        [Export] public string FactionTag { get; set; } = "";

        [ExportGroup("Narrative")]
        [Export(PropertyHint.MultilineText)] public string Briefing { get; set; } = "";
        /// <summary>Briefing as Marius tells it through the communicator (Spanish). Empty = the English one.</summary>
        [Export(PropertyHint.MultilineText)] public string BriefingSpanish { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Truth { get; set; } = "";

        [ExportGroup("Progression")]
        /// <summary>Cases to complete first. Empty = available from the start. A null entry locks the case.</summary>
        // No initializer on purpose: a default typed array of its own class would
        // make the script reference itself and leak at exit.
        [Export] public Godot.Collections.Array<CaseData> Prerequisites { get; set; }
        /// <summary>Scene loaded when the player enters this case from the Lobby.</summary>
        [Export] public string WorldSceneName { get; set; } = "";

        [ExportGroup("Gameplay Data")]
        [Export] public Godot.Collections.Array<RuneShard> AvailableShards { get; set; } = new();
        [Export] public Godot.Collections.Array<RuneShard> RequiredShards { get; set; } = new();
        [Export] public Godot.Collections.Array<NPCProfile> Npcs { get; set; } = new();
        [Export] public Godot.Collections.Array<CaseObjectiveData> Objectives { get; set; } = new();
        [Export] public Godot.Collections.Array<CaseEndingData> Endings { get; set; } = new();
        /// <summary>Wide illustration shown in the Lobby case file (about 3.4:1). Optional.</summary>
        [Export] public Texture2D CoverArt { get; set; }
        /// <summary>Hook shown in the Lobby while the case is locked. Sells the case, not its truth.</summary>
        [Export(PropertyHint.MultilineText)] public string LockedTeaser { get; set; } = "";

        public string BriefingForCommunicator => CaseBriefing.ForCommunicator(Briefing, BriefingSpanish);

        IReadOnlyList<ICaseData> ICaseData.Prerequisites => Prerequisites?.ToArray() ?? System.Array.Empty<CaseData>();
        IReadOnlyList<IRuneShard> ICaseData.AvailableShards => AvailableShards?.ToArray() ?? System.Array.Empty<RuneShard>();
        IReadOnlyList<IRuneShard> ICaseData.RequiredShards => RequiredShards?.ToArray() ?? System.Array.Empty<RuneShard>();
        IReadOnlyList<INpcProfile> ICaseData.Npcs => Npcs?.ToArray() ?? System.Array.Empty<NPCProfile>();
        IReadOnlyList<CaseObjective> ICaseData.Objectives =>
            Converted(Objectives, ref _objectiveSources, ref _objectives, o => o != null ? o.ToObjective() : default);
        IReadOnlyList<CaseEnding> ICaseData.Endings =>
            Converted(Endings, ref _endingSources, ref _endings, e => e != null ? e.ToEnding() : default);

        // State.CurrentObjective reads these on every event, so the converted structs are kept
        // until the exported array holds different entries. Edits to a field of an entry after
        // the first read are not seen; the .tres data does not change while a case runs.
        private CaseObjectiveData[] _objectiveSources;
        private CaseObjective[] _objectives;
        private CaseEndingData[] _endingSources;
        private CaseEnding[] _endings;

        private static TOut[] Converted<[MustBeVariant] TIn, TOut>(Godot.Collections.Array<TIn> source, ref TIn[] keys,
            ref TOut[] cache, System.Func<TIn, TOut> convert) where TIn : GodotObject
        {
            if (source == null) return System.Array.Empty<TOut>();
            if (keys != null && keys.Length == source.Count)
            {
                bool same = true;
                for (int i = 0; i < keys.Length && same; i++) same = ReferenceEquals(keys[i], source[i]);
                if (same) return cache;
            }
            keys = source.ToArray();
            cache = keys.Select(convert).ToArray();
            return cache;
        }
    }
}
