using System.Collections.Generic;
using G3MM4.Cases;
using G3MM4.Interrogation;
using G3MM4.Lobby;
using G3MM4.Prompts;
using G3MM4.Shards;

namespace G3MM4.Tests.Support
{
    /// <summary>Settable stand-ins for the data resources, so Core logic runs without Godot.</summary>
    internal sealed class FakeCaseData : ICaseData
    {
        public string CaseId { get; set; }
        public string Title { get; set; }
        public CaseDifficulty Difficulty { get; set; }
        public string LocationId { get; set; }
        public string FactionTag { get; set; }
        public string Briefing { get; set; }
        public string BriefingSpanish { get; set; }
        public string BriefingForCommunicator => CaseBriefing.ForCommunicator(Briefing, BriefingSpanish);
        public string Truth { get; set; }
        public IReadOnlyList<ICaseData> Prerequisites { get; set; }
        public string WorldSceneName { get; set; }
        public IReadOnlyList<IRuneShard> AvailableShards { get; set; }
        public IReadOnlyList<IRuneShard> RequiredShards { get; set; }
        public IReadOnlyList<INpcProfile> Npcs { get; set; }
        public IReadOnlyList<CaseObjective> Objectives { get; set; }
        public IReadOnlyList<CaseEnding> Endings { get; set; }
        public string LockedTeaser { get; set; }
    }

    internal sealed class FakeLobbyCaseRegistry : ILobbyCaseRegistry
    {
        public List<LobbyCaseEntry> Entries { get; } = new();
        public IReadOnlyList<LobbyCaseEntry> Cases => Entries;
    }

    internal sealed class FakeRuneShard : IRuneShard
    {
        public string RuneId { get; set; }
        public string DisplayName { get; set; }
        public string AncestralWord { get; set; }
        public string BajoDialecto { get; set; }
        public RuneShardCategory Category { get; set; }
        public RuneShardRarity Rarity { get; set; }
        public RuneShardState InitialState { get; set; }
        public string GrammarTag { get; set; }
        public string TopicTag { get; set; }
        public string FactionTag { get; set; }
        public int PowerLevel { get; set; } = 1;
        public string Description { get; set; }
    }

    internal sealed class FakePromptAsset : IPromptAsset
    {
        public string PromptId { get; set; }
        public string Purpose { get; set; }
        public string Template { get; set; }
        public string DtoName { get; set; }
        public string Difficulty { get; set; }
        public string Theme { get; set; }
        public string GrammarFocus { get; set; }
        public IReadOnlyList<string> FewShots { get; set; }
        public string BuildRaw() => PromptRawBuilder.Build(Template, FewShots);
    }
}
