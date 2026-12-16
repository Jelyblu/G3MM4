using System.Collections.Generic;
using G3MM4.Prompts;
using G3MM4.Shards;

namespace G3MM4.Interrogation
{
    /// <summary>
    /// NPC identity, interrogation behavior and LLM prompt context.
    /// Implemented by the <c>NPCProfile</c> resource. The portrait is a
    /// Godot texture and lives only on the resource.
    /// </summary>
    public interface INpcProfile
    {
        string NpcId { get; }
        string DisplayName { get; }
        NPCRole Role { get; }
        string FactionTag { get; }
        NPCDisposition Disposition { get; }
        /// <summary>In [-1, 1].</summary>
        float BaseTension { get; }
        /// <summary>In [0, 1].</summary>
        float StartingCooperation { get; }
        string GrammarFocus { get; }
        IPromptAsset SystemPromptAsset { get; }
        /// <summary>Legacy inline template, used when no prompt asset has a template.</summary>
        string LegacySystemPrompt { get; }
        /// <summary>Resolved prompt; see <see cref="NpcSystemPrompt.Resolve"/>.</summary>
        string SystemPrompt { get; }
        string ShortBio { get; }
        IReadOnlyList<IRuneShard> RewardShards { get; }
    }
}
