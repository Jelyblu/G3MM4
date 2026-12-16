using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Shards
{
    /// <summary>Stores one <see cref="ShardSynergy"/> inside a <see cref="ShardLoadoutConfig"/>.</summary>
    [GlobalClass]
    public partial class ShardSynergyData : Resource
    {
        [Export] public string SynergyId { get; set; } = "";
        /// <summary>Matches a shard's topic tag (exact, or as prefix before '-') or its faction tag.</summary>
        [Export] public string Tag { get; set; } = "";
        [Export(PropertyHint.Range, "1,10,1,or_greater")] public int MinEquipped { get; set; }
        /// <summary>Shown in G3MM4's internal UI (Spanish).</summary>
        [Export] public string Title { get; set; } = "";
        /// <summary>English line added to LLM prompts while the synergy is active.</summary>
        [Export(PropertyHint.MultilineText)] public string PromptHint { get; set; } = "";

        [ExportGroup("Interrogation effect")]
        /// <summary>NPC faction tags this synergy helps with (exact match, any case).</summary>
        [Export] public string[] NpcFactions { get; set; } = System.Array.Empty<string>();
        [Export(PropertyHint.Range, "0,0.3")] public float StartingCooperationBonus { get; set; }
        [Export(PropertyHint.Range, "0,0.75")] public float PenaltyReduction { get; set; }

        public ShardSynergy ToSynergy() => new ShardSynergy(SynergyId, Tag, MinEquipped, Title, PromptHint,
            NpcFactions, StartingCooperationBonus, PenaltyReduction);
    }
}
