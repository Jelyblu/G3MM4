using System.Text;
using G3MM4.Shards;

namespace G3MM4.Interrogation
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

            // "\n" spelled out, not AppendLine, so the prompt is the same on every platform.
            var sb = new StringBuilder();
            sb.Append("G3MM4's installed language modules (chosen before the case):").Append('\n');
            foreach (IRuneShard shard in loadout.Equipped)
            {
                if (shard == null) continue;
                string word = !string.IsNullOrWhiteSpace(shard.AncestralWord)
                    ? shard.AncestralWord : shard.DisplayName;
                sb.Append($"- {word}").Append('\n');
            }

            foreach (ShardSynergy synergy in loadout.ActiveSynergies)
            {
                if (string.IsNullOrWhiteSpace(synergy.PromptHint)) continue;
                sb.Append($"- Active module synergy: {synergy.PromptHint}").Append('\n');
            }

            sb.Append("If G3MM4 uses this vocabulary correctly, let the NPC notice and respond with a little more respect.").Append('\n');
            sb.Append('\n');
            return sb.ToString();
        }
    }
}
