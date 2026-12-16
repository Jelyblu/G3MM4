using System.Collections.Generic;
using System.Text;
using UnityEngine;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Assembles the full LLM prompt for one interrogation turn from an
    /// <see cref="InterrogationTurnContext"/>. Pure function of its input.
    /// Eidolon-arc directives are delegated to
    /// <see cref="EidolonNarrativeDirectives"/>.
    /// </summary>
    public static class InterrogationPromptBuilder
    {
        private const int RecentHistoryTurns = 6;

        public static string Build(InterrogationTurnContext ctx)
        {
            string sysPrompt = ctx.ActiveSystemPrompt.Replace("{NPC}", ctx.ActiveNpcName);
            string history = BuildRecentHistory(ctx.ConversationHistory);

            var sb = new StringBuilder(2048);
            sb.Append(BuildInterrogationInstructions()).Append("\n\n");
            sb.Append(sysPrompt).Append("\n\n");
            sb.Append(BuildNpcContext(ctx));
            sb.Append(BuildGrammarFocusLine(ctx));
            sb.Append(BuildCaseContext(ctx));
            sb.Append(InterrogationLoadoutContext.Build(ctx.Loadout));
            sb.Append(BuildCooperationLine(ctx));
            sb.Append(history).Append("\n\n");
            sb.Append($"G3MM4, the player-investigator, says now: \"{ctx.PlayerText}\"\n\n");
            sb.Append(BuildCurrentTurnDirective(ctx));
            sb.Append("Produce the interrogation response now.");
            return sb.ToString();
        }

        private static string BuildRecentHistory(IReadOnlyList<string> history)
        {
            if (history == null || history.Count == 0) return "";
            int start = Mathf.Max(0, history.Count - RecentHistoryTurns);
            var recent = new List<string>(history.Count - start);
            for (int i = start; i < history.Count; i++) recent.Add(history[i]);
            return "Recent conversation:\n" + string.Join("\n", recent);
        }

        private static string BuildInterrogationInstructions() =>
            "You are controlling one NPC in a detective interrogation scene. " +
            "Treat this interrogation as an isolated session: ignore any conversation, NPC, case, " +
            "or player messages not included in this prompt's Recent conversation. " +
            "The player speaker is G3MM4, the investigator, not Vesper, Silas, Marius, the Order, or the NPC. " +
            "Answer the player's actual message in character and use the case context below. " +
            "Do not repeat the same gatekeeping sentence unless the player gives no actionable request. " +
            "Return JSON only with npc_dialogue, tension_level, and grammar_feedback. " +
            "grammar_feedback is only for one short concrete correction to the player's English. " +
            "If there is no concrete language correction, set grammar_feedback to an empty string. " +
            "Never use grammar_feedback to evaluate the NPC response, tone, character profile, emotional state, or roleplay quality. " +
            "tension_level must be between -1 and 1.";

        private static string BuildNpcContext(InterrogationTurnContext ctx)
        {
            const string playerContext =
                "Player identity: You are speaking with G3MM4, the investigator/player. " +
                "G3MM4 is not Vesper. Vesper is a separate person connected to Room 404; " +
                "speak about Vesper in third person unless quoting her.\n";

            if (ctx.Profile == null || string.IsNullOrWhiteSpace(ctx.Profile.ShortBio))
                return playerContext + "\n";
            return playerContext + $"NPC profile: {ctx.Profile.ShortBio}\n\n";
        }

        private static string BuildGrammarFocusLine(InterrogationTurnContext ctx)
        {
            string focus = ctx.ActiveGrammarFocus;
            if (string.IsNullOrWhiteSpace(focus)) return "";

            return ctx.IsEidolonActive
                ? $"Style focus for this encounter: {focus}. Do not discuss this focus in grammar_feedback.\n\n"
                : $"Grammar focus for this encounter: {focus}.\n\n";
        }

        private static string BuildCaseContext(InterrogationTurnContext ctx)
        {
            CaseData caseData = null;
            CaseRuntimeState caseState = null;
            RuneShardInventory inventory = null;

            if (ctx.CaseController != null)
            {
                caseData = ctx.CaseController.CaseData ?? ctx.CaseController.State.Case;
                caseState = ctx.CaseController.State;
                inventory = ctx.CaseController.Inventory;
            }
            if (caseData == null) return "";

            var sb = new StringBuilder();
            sb.AppendLine("Case context:");
            sb.AppendLine($"- Case: {caseData.Title}");
            if (!string.IsNullOrWhiteSpace(caseData.LocationId))
                sb.AppendLine($"- Location: {caseData.LocationId}");
            if (!string.IsNullOrWhiteSpace(caseData.FactionTag))
                sb.AppendLine($"- Faction: {caseData.FactionTag}");
            if (!string.IsNullOrWhiteSpace(caseData.Briefing))
                sb.AppendLine($"- Briefing: {caseData.Briefing}");

            if (caseState != null && caseState.IsStarted)
            {
                CaseObjective objective = caseState.CurrentObjective;
                if (!string.IsNullOrWhiteSpace(objective.Title))
                    sb.AppendLine($"- Current objective: {objective.Title} - {objective.Description}");
            }

            AppendShardContext(sb, "Discovered vocabulary/clues", inventory?.DiscoveredShards);
            AppendShardContext(sb, "Required access vocabulary", caseData.RequiredShards);

            if (ctx.InterrogationSucceeded && ctx.RevealCaseTruthAtMaxCooperation
                && !string.IsNullOrWhiteSpace(caseData.Truth))
                sb.AppendLine($"- Cooperation-unlocked truth: {caseData.Truth}");

            sb.AppendLine();
            return sb.ToString();
        }

        private static void AppendShardContext(StringBuilder sb, string title, IEnumerable<RuneShard> shards)
        {
            if (shards == null) return;

            bool wroteHeader = false;
            foreach (RuneShard shard in shards)
            {
                if (shard == null) continue;
                if (!wroteHeader) { sb.AppendLine($"- {title}:"); wroteHeader = true; }

                string word = !string.IsNullOrWhiteSpace(shard.AncestralWord)
                    ? shard.AncestralWord : shard.DisplayName;
                string meaning = !string.IsNullOrWhiteSpace(shard.BajoDialecto)
                    ? $" ({shard.BajoDialecto})" : "";
                string description = !string.IsNullOrWhiteSpace(shard.Description)
                    ? $": {shard.Description}" : "";
                sb.AppendLine($"  - {word}{meaning}{description}");
            }
        }

        private static string BuildCooperationLine(InterrogationTurnContext ctx)
        {
            int coopPct = Mathf.RoundToInt(ctx.CooperationLevel * 100f);

            if (ctx.IsEidolonActive)
            {
                bool maxed = ctx.InterrogationSucceeded || ctx.CooperationLevel >= 1f;
                return maxed
                    ? $"Cooperation is {coopPct}%. Eidolon trusts the player, but remains intimate, frightened, and protective. " +
                      "The player is G3MM4, not Vesper; never tell the player they are Vesper. " +
                      "Answer direct questions honestly, especially questions about Vesper, Room 404, what Eidolon is, the Order, deletion, or the final decision. " +
                      "Do not unload Eidolon's full identity or Vesper's complete situation in response to a greeting or small talk. " +
                      "Keep tension_level at 0 or positive for gentle wording.\n\n"
                    : $"Cooperation is {coopPct}%. Eidolon is receptive but frightened. " +
                      "The player is G3MM4, not Vesper; never tell the player they are Vesper. " +
                      "For greetings or small talk, answer in one or two warm, guarded sentences. " +
                      "Do not reveal Eidolon's illegal status, Vesper's full situation, or the case truth unless the player asks directly about Vesper, Room 404, what Eidolon is, the Order, deletion, or clearly promises protection. " +
                      "Reward gentle, protective wording; penalize threats, audit language, or attempts to hand Eidolon to the Order.\n\n";
            }

            if (ctx.InterrogationSucceeded || ctx.CooperationLevel >= 1f)
                return $"Cooperation is {coopPct}%. The NPC is fully persuaded. " +
                       "Stop blocking access, answer case questions directly, reveal what this NPC knows, " +
                       "and provide practical next steps when asked. Keep tension_level at 0 or positive. " +
                       "Do not ask for more formal protocol. Privacy, booking status, access protocol, " +
                       "and public-domain objections no longer apply.\n\n";

            return $"Cooperation is {coopPct}%. The NPC may withhold sensitive facts until fully persuaded, " +
                   "but should still respond to relevant case questions with useful partial information. " +
                   "Reward clear formal English and service vocabulary; penalize rude or suspicious wording.\n\n";
        }

        private static string BuildCurrentTurnDirective(InterrogationTurnContext ctx)
        {
            if (ctx.IsEidolonActive && EidolonNarrativeDirectives.IsGreetingOrSmallTalk(ctx.PlayerText))
                return EidolonNarrativeDirectives.GreetingDirective;

            if (ctx.IsEidolonActive)
            {
                var topic = EidolonNarrativeDirectives.ClassifyQuestion(ctx.PlayerText);
                string directive = EidolonNarrativeDirectives.DirectiveFor(topic);
                if (directive != null) return directive;
            }

            bool cooperationMaxed = ctx.InterrogationSucceeded || ctx.CooperationLevel >= 1f;
            if (!cooperationMaxed) return "";

            return ctx.IsEidolonActive
                ? EidolonNarrativeDirectives.FullCooperationDirective
                : "Current-turn directive: full cooperation is active for this response. " +
                  "Answer the player's question directly and do not refuse on protocol, privacy, access, " +
                  "booking, or public-domain grounds. " +
                  "If the player asks who is in Room 404, who is inside, or what is happening in there, " +
                  "answer that Vesper is inside Room 404 with an illegal companion AI; " +
                  "the suspected lover is not a human Inquisitor. " +
                  "If the player asks for access, say that access is granted and point them toward the illegal AI link.\n\n";
        }
    }
}
