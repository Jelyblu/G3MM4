using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Shards
{
    /// <summary>Editable vocabulary unit used by cases, interrogations and the loadout.</summary>
    [GlobalClass]
    public partial class RuneShard : Resource, IRuneShard
    {
        [ExportGroup("Identity")]
        [Export] public string RuneId { get; set; } = "";
        [Export] public string DisplayName { get; set; } = "";

        [ExportGroup("Language")]
        /// <summary>English word or phrase used by the world.</summary>
        [Export] public string AncestralWord { get; set; } = "";
        /// <summary>Spanish meaning shown in G3MM4's internal UI.</summary>
        [Export] public string BajoDialecto { get; set; } = "";

        [ExportGroup("Classification")]
        [Export] public RuneShardCategory Category { get; set; }
        [Export] public RuneShardRarity Rarity { get; set; } = RuneShardRarity.Common;
        [Export] public RuneShardState InitialState { get; set; } = RuneShardState.Locked;
        [Export] public string GrammarTag { get; set; } = "";
        [Export] public string TopicTag { get; set; } = "";
        [Export] public string FactionTag { get; set; } = "";
        [Export(PropertyHint.Range, "1,10,1,or_greater")] public int PowerLevel { get; set; } = 1;

        [ExportGroup("Presentation")]
        [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    }
}
