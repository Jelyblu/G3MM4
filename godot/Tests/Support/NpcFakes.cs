using System.Collections.Generic;
using G3MM4.Interrogation;
using G3MM4.Prompts;
using G3MM4.Shards;

namespace G3MM4.Tests.Support
{
    /// <summary>Settable stand-in for the <c>NPCProfile</c> resource.</summary>
    internal sealed class FakeNpcProfile : INpcProfile
    {
        public string NpcId { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public NPCRole Role { get; set; }
        public string FactionTag { get; set; } = "";
        public NPCDisposition Disposition { get; set; }
        public float BaseTension { get; set; }
        public float StartingCooperation { get; set; }
        public string GrammarFocus { get; set; } = "";
        public IPromptAsset SystemPromptAsset { get; set; }
        public string LegacySystemPrompt { get; set; } = "";
        public string SystemPrompt => NpcSystemPrompt.Resolve(SystemPromptAsset, LegacySystemPrompt);
        public string ShortBio { get; set; } = "";
        public IReadOnlyList<IRuneShard> RewardShards { get; set; } = new IRuneShard[0];
    }
}
