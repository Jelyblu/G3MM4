using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Shards.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// What the Lobby loadout does to one interrogation's numbers (GDD §5.5,
    /// "aprender = progresar"). Plain C#, no Unity objects, one per encounter:
    /// <list type="bullet">
    /// <item>Active synergies that list the NPC's faction raise the starting
    /// cooperation and soften cooperation losses.</item>
    /// <item>Each equipped shard the player actually writes in a turn the NPC
    /// did not penalize adds a bonus by rarity, once per shard.</item>
    /// </list>
    /// With no loadout every method is a no-op, so scenes opened on their own
    /// play exactly as before.
    /// </summary>
    public sealed class InterrogationLoadoutEffects
    {
        public const float CommonUsageBonus = 0.03f;
        public const float RareUsageBonus = 0.05f;
        public const float EpicUsageBonus = 0.08f;

        private readonly List<RuneShard> _equipped = new List<RuneShard>();
        private readonly List<ShardSynergy> _relevant = new List<ShardSynergy>();
        private readonly HashSet<RuneShard> _credited = new HashSet<RuneShard>();

        public InterrogationLoadoutEffects(ShardLoadoutSnapshot loadout, string npcFaction)
        {
            if (loadout == null) return;
            foreach (var shard in loadout.Equipped)
                if (shard != null) _equipped.Add(shard);
            foreach (var synergy in loadout.ActiveSynergies)
                if (synergy.HasInterrogationEffect && synergy.HelpsWithFaction(npcFaction))
                    _relevant.Add(synergy);
        }

        public IReadOnlyList<ShardSynergy> RelevantSynergies => _relevant;

        public float StartingBonus
        {
            get
            {
                float total = 0f;
                foreach (var s in _relevant) total += s.StartingCooperationBonus;
                return Math.Min(total, ShardSynergy.MaxStartingBonus);
            }
        }

        // Synergies don't stack on losses: the strongest one applies.
        public float PenaltyReduction
        {
            get
            {
                float best = 0f;
                foreach (var s in _relevant) best = Math.Max(best, s.PenaltyReduction);
                return best;
            }
        }

        public float AdjustCooperationDelta(float delta) =>
            delta < 0f ? delta * (1f - PenaltyReduction) : delta;

        /// <summary>
        /// Credits equipped shards written in <paramref name="playerText"/>.
        /// Nothing is credited on a turn with negative tension: a word used
        /// rudely or wrongly earns nothing, and stays available for later.
        /// </summary>
        public float CreditShardUsage(string playerText, float tension, List<RuneShard> creditedThisTurn = null)
        {
            if (tension < 0f || string.IsNullOrWhiteSpace(playerText)) return 0f;
            float bonus = 0f;
            foreach (var shard in _equipped)
            {
                if (_credited.Contains(shard) || !Mentions(playerText, shard)) continue;
                _credited.Add(shard);
                bonus += UsageBonus(shard.Rarity);
                creditedThisTurn?.Add(shard);
            }
            return bonus;
        }

        /// <summary>Spanish system line for the start of the encounter, or "" when nothing applies.</summary>
        public string StartMessage()
        {
            if (_relevant.Count == 0) return "";
            var names = new List<string>();
            foreach (var s in _relevant) names.Add(ShardSynergyEffectText.Describe(s));
            return "-- MÓDULOS ACTIVOS -- " + string.Join("; ", names);
        }

        /// <summary>Spanish system line for shards credited in one turn, or "" when none.</summary>
        public static string UsageMessage(IReadOnlyList<RuneShard> credited, float bonus)
        {
            if (credited == null || credited.Count == 0 || bonus <= 0f) return "";
            var words = new List<string>();
            foreach (var shard in credited) words.Add(WordOf(shard));
            return $"-- MÓDULO USADO -- {string.Join(", ", words)}: +{ShardSynergyEffectText.Percent(bonus)} de cooperación";
        }

        public static float UsageBonus(RuneShardRarity rarity)
        {
            switch (rarity)
            {
                case RuneShardRarity.Rare: return RareUsageBonus;
                case RuneShardRarity.Epic: return EpicUsageBonus;
                default: return CommonUsageBonus;
            }
        }

        public static string WordOf(RuneShard shard) =>
            shard == null ? "" :
            !string.IsNullOrWhiteSpace(shard.AncestralWord) ? shard.AncestralWord.Trim() :
            (shard.DisplayName ?? "").Trim();

        // Whole words, any case, any run of spaces: "Two  glasses" counts for "TWO GLASSES",
        // "rooms" does not count for "ROOM".
        public static bool Mentions(string text, RuneShard shard)
        {
            string word = WordOf(shard);
            if (string.IsNullOrEmpty(text) || word.Length == 0) return false;
            string[] parts = word.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++) parts[i] = Regex.Escape(parts[i]);
            string pattern = @"(?<![\p{L}\p{N}])" + string.Join(@"\s+", parts) + @"(?![\p{L}\p{N}])";
            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
    }
}
