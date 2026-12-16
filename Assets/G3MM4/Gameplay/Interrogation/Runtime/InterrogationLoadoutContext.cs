using System.Text;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Shards.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Prompt lines for the modules G3MM4 installed in the Lobby (GDD §5.5).
    /// Kept apart from <see cref="InterrogationPromptBuilder"/> so the builder
    /// stays small; returns "" when there is no loadout, so scenes played on
    /// their own produce the same prompt as before.
    /// </summary>
    public static class InterrogationLoadoutContext
    {
        public static string Build(ShardLoadoutSnapshot loadout)
        {
            if (loadout == null || loadout.IsEmpty) return "";

            var sb = new StringBuilder();
            sb.AppendLine("G3MM4's installed language modules (chosen before the case):");
            foreach (RuneShard shard in loadout.Equipped)
            {
                if (shard == null) continue;
                string word = !string.IsNullOrWhiteSpace(shard.AncestralWord)
                    ? shard.AncestralWord : shard.DisplayName;
                sb.AppendLine($"- {word}");
            }

            foreach (ShardSynergy synergy in loadout.ActiveSynergies)
            {
                if (string.IsNullOrWhiteSpace(synergy.PromptHint)) continue;
                sb.AppendLine($"- Active module synergy: {synergy.PromptHint}");
            }

            sb.AppendLine("If G3MM4 uses this vocabulary correctly, let the NPC notice and respond with a little more respect.");
            sb.AppendLine();
            return sb.ToString();
        }
    }
}
