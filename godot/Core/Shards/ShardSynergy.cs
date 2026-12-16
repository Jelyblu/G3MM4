using System;

namespace G3MM4.Shards
{
    /// <summary>
    /// A loadout bonus (GDD §5.5): equipping at least <see cref="MinEquipped"/>
    /// shards whose topic or faction matches <see cref="Tag"/> activates it.
    /// Systems read <see cref="PromptHint"/> to change how the world answers,
    /// and in interrogations against an NPC whose faction is listed in
    /// <see cref="NpcFactions"/> the synergy also changes the numbers:
    /// starting cooperation and how much a bad turn costs.
    /// A plain value; the <c>ShardSynergyData</c> resource stores one.
    /// </summary>
    public readonly struct ShardSynergy
    {
        public const float MaxStartingBonus = 0.3f;
        public const float MaxPenaltyReduction = 0.75f;

        private readonly string[] _npcFactions;
        private readonly int _minEquipped;
        private readonly float _startingCooperationBonus;
        private readonly float _penaltyReduction;

        public ShardSynergy(string synergyId, string tag, int minEquipped, string title, string promptHint)
            : this(synergyId, tag, minEquipped, title, promptHint, null, 0f, 0f) { }

        public ShardSynergy(string synergyId, string tag, int minEquipped, string title, string promptHint,
            string[] npcFactions, float startingCooperationBonus, float penaltyReduction)
        {
            SynergyId = synergyId;
            Tag = tag;
            _minEquipped = minEquipped;
            Title = title;
            PromptHint = promptHint;
            _npcFactions = npcFactions;
            _startingCooperationBonus = startingCooperationBonus;
            _penaltyReduction = penaltyReduction;
        }

        public string SynergyId { get; }
        public string Tag { get; }
        public int MinEquipped => Math.Max(1, _minEquipped);
        public string Title { get; }
        public string PromptHint { get; }
        public string[] NpcFactions => _npcFactions ?? Array.Empty<string>();
        public float StartingCooperationBonus => Math.Clamp(_startingCooperationBonus, 0f, MaxStartingBonus);
        public float PenaltyReduction => Math.Clamp(_penaltyReduction, 0f, MaxPenaltyReduction);
        public bool HasInterrogationEffect =>
            NpcFactions.Length > 0 && (StartingCooperationBonus > 0f || PenaltyReduction > 0f);

        public bool HelpsWithFaction(string npcFaction)
        {
            if (string.IsNullOrWhiteSpace(npcFaction)) return false;
            string wanted = npcFaction.Trim();
            foreach (var faction in NpcFactions)
                if (!string.IsNullOrWhiteSpace(faction)
                    && string.Equals(faction.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
