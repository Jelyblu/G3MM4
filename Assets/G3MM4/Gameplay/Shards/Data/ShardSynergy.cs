using System;
using UnityEngine;

namespace G3MM4.Gameplay.Shards.Data
{
    /// <summary>
    /// A loadout bonus (GDD §5.5): equipping at least <see cref="MinEquipped"/>
    /// shards whose topic or faction matches <see cref="Tag"/> activates it.
    /// Systems read <see cref="PromptHint"/> to change how the world answers,
    /// and in interrogations against an NPC whose faction is listed in
    /// <see cref="NpcFactions"/> the synergy also changes the numbers:
    /// starting cooperation and how much a bad turn costs.
    /// </summary>
    [Serializable]
    public struct ShardSynergy
    {
        public const float MaxStartingBonus = 0.3f;
        public const float MaxPenaltyReduction = 0.75f;

        [SerializeField] private string _synergyId;
        [Tooltip("Matches a shard's topic tag (exact, or as prefix before '-': 'corporate' matches 'corporate-legal') or its faction tag.")]
        [SerializeField] private string _tag;
        [Min(1)]
        [SerializeField] private int _minEquipped;
        [Tooltip("Shown in G3MM4's internal UI (Spanish).")]
        [SerializeField] private string _title;
        [Tooltip("English line added to LLM prompts while the synergy is active.")]
        [TextArea(2, 4)]
        [SerializeField] private string _promptHint;

        [Header("Interrogation effect")]
        [Tooltip("NPCProfile faction tags this synergy helps with (exact match, any case).")]
        [SerializeField] private string[] _npcFactions;
        [Tooltip("Added to the NPC's starting cooperation (0..1 scale).")]
        [Range(0f, MaxStartingBonus)]
        [SerializeField] private float _startingCooperationBonus;
        [Tooltip("Fraction of a cooperation loss that is ignored (0 = none, 0.5 = half).")]
        [Range(0f, MaxPenaltyReduction)]
        [SerializeField] private float _penaltyReduction;

        public ShardSynergy(string synergyId, string tag, int minEquipped, string title, string promptHint)
            : this(synergyId, tag, minEquipped, title, promptHint, null, 0f, 0f) { }

        public ShardSynergy(string synergyId, string tag, int minEquipped, string title, string promptHint,
            string[] npcFactions, float startingCooperationBonus, float penaltyReduction)
        {
            _synergyId = synergyId;
            _tag = tag;
            _minEquipped = minEquipped;
            _title = title;
            _promptHint = promptHint;
            _npcFactions = npcFactions;
            _startingCooperationBonus = startingCooperationBonus;
            _penaltyReduction = penaltyReduction;
        }

        public string SynergyId => _synergyId;
        public string Tag => _tag;
        public int MinEquipped => Mathf.Max(1, _minEquipped);
        public string Title => _title;
        public string PromptHint => _promptHint;
        public string[] NpcFactions => _npcFactions ?? Array.Empty<string>();
        public float StartingCooperationBonus => Mathf.Clamp(_startingCooperationBonus, 0f, MaxStartingBonus);
        public float PenaltyReduction => Mathf.Clamp(_penaltyReduction, 0f, MaxPenaltyReduction);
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
