using System.Collections.Generic;
using System.Linq;
using G3MM4.Game.Prompts;
using G3MM4.Game.Shards;
using G3MM4.Game.Speech.Data;
using G3MM4.Interrogation;
using G3MM4.Prompts;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Interrogation
{
    /// <summary>NPC identity, interrogation behavior and LLM prompt context.</summary>
    [GlobalClass]
    public partial class NPCProfile : Resource, INpcProfile
    {
        [ExportGroup("Identity")]
        [Export] public string NpcId { get; set; } = "";
        [Export] public string DisplayName { get; set; } = "";
        [Export] public NPCRole Role { get; set; }
        [Export] public string FactionTag { get; set; } = "";
        [Export] public Texture2D Portrait { get; set; }
        /// <summary>How its English lines sound when read aloud; empty is the default voice.</summary>
        [Export] public VoiceProfile Voice { get; set; }

        [ExportGroup("Interrogation")]
        [Export] public NPCDisposition Disposition { get; set; } = NPCDisposition.Neutral;
        [Export(PropertyHint.Range, "-1,1")] public float BaseTension { get; set; }
        [Export(PropertyHint.Range, "0,1")] public float StartingCooperation { get; set; } = 0.5f;
        [Export] public string GrammarFocus { get; set; } = "";

        [ExportGroup("Prompting")]
        /// <summary>Preferred: if it has a template, its BuildRaw() overrides the legacy string.</summary>
        [Export] public PromptAsset SystemPromptAsset { get; set; }
        /// <summary>Legacy inline template, kept for older NPCs.</summary>
        [Export(PropertyHint.MultilineText)] public string LegacySystemPrompt { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string ShortBio { get; set; } = "";

        [ExportGroup("Rewards")]
        [Export] public Godot.Collections.Array<RuneShard> RewardShards { get; set; } = new();

        IPromptAsset INpcProfile.SystemPromptAsset => SystemPromptAsset;
        public string SystemPrompt => NpcSystemPrompt.Resolve(SystemPromptAsset, LegacySystemPrompt);
        IReadOnlyList<IRuneShard> INpcProfile.RewardShards => RewardShards?.ToArray() ?? System.Array.Empty<RuneShard>();
    }
}
