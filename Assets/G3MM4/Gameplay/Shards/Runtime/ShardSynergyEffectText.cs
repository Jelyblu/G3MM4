using System.Collections.Generic;
using System.Globalization;
using System.Text;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Shards.Runtime
{
    /// <summary>
    /// Spanish descriptions of synergy effects for G3MM4's internal UI
    /// (GDD §3: everything inside G3MM4 is in the player's language).
    /// </summary>
    public static class ShardSynergyEffectText
    {
        public static string Describe(ShardSynergy synergy)
        {
            if (!synergy.HasInterrogationEffect) return synergy.Title;
            var parts = new List<string>();
            if (synergy.StartingCooperationBonus > 0f)
                parts.Add($"+{Percent(synergy.StartingCooperationBonus)} de cooperación inicial");
            if (synergy.PenaltyReduction > 0f)
                parts.Add($"{Percent(synergy.PenaltyReduction)} menos de pérdida por turno malo");
            return $"{synergy.Title} ({string.Join(", ", parts)})";
        }

        public static string DescribeAll(IReadOnlyList<ShardSynergy> active)
        {
            if (active == null || active.Count == 0) return "Sin sinergias activas.";
            var sb = new StringBuilder("Sinergias activas: ");
            for (int i = 0; i < active.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                sb.Append(Describe(active[i]));
            }
            return sb.ToString();
        }

        public static string Percent(float value) =>
            ((int)System.Math.Round(value * 100f)).ToString(CultureInfo.InvariantCulture) + "%";
    }
}
