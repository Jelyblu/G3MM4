using System.Collections.Generic;
using G3MM4.Interrogation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>InterrogationPromptBuilder.Build</c>, ported from
    /// Unity. Unity built the context through reflection with a 9-argument
    /// constructor whose case slot was a null CaseController; the Godot
    /// context takes the case data, state and inventory instead, all null here.
    /// Byte-for-byte comparisons live in <see cref="InterrogationPromptGoldenTests"/>.
    /// </summary>
    public class InterrogationPromptBuilderTests
    {
        [Test]
        public void Build_ContainsCorePromptSections()
        {
            string result = Build(playerText: "Where is the terminal?", conversationHistory: null);

            StringAssert.Contains("You are controlling one NPC", result);
            StringAssert.Contains("Return JSON only with npc_dialogue, tension_level, and grammar_feedback", result);
            StringAssert.Contains("Player identity: You are speaking with G3MM4", result);
            StringAssert.Contains("G3MM4, the player-investigator, says now: \"Where is the terminal?\"", result);
            StringAssert.Contains("Produce the interrogation response now.", result);
        }

        [Test]
        public void Build_SubstitutesNpcPlaceholderInSystemPrompt()
        {
            string result = Build(
                playerText: "Hello",
                npcName: "Kaito",
                systemPrompt: "You are {NPC}, a cyberpunk informant.");

            StringAssert.Contains("You are Kaito, a cyberpunk informant.", result);
            StringAssert.DoesNotContain("{NPC}", result);
        }

        [Test]
        public void Build_IncludesRecentConversationHeader()
        {
            var history = new List<string>
            {
                "G3MM4: \"Hi.\"",
                "NPC: \"What do you want?\"",
                "G3MM4: \"Room 404 access.\"",
            };

            string result = Build(playerText: "Please help me.", conversationHistory: history);

            StringAssert.Contains("Recent conversation:", result);
            StringAssert.Contains("G3MM4: \"Hi.\"", result);
            StringAssert.Contains("NPC: \"What do you want?\"", result);
        }

        [Test]
        public void Build_LimitsRecentHistoryToSixTurns()
        {
            // The builder must only include the last 6 turns of history —
            // older lines are dropped to keep the prompt short.
            var history = new List<string>();
            for (int i = 1; i <= 10; i++)
                history.Add($"Line{i}");

            string result = Build(playerText: "next", conversationHistory: history);

            StringAssert.Contains("Line5", result);   // Last 6 = Line5..Line10
            StringAssert.Contains("Line10", result);
            StringAssert.DoesNotContain("Line1\n", result);
            StringAssert.DoesNotContain("Line4\n", result);
        }

        [Test]
        public void Build_OmitsRecentConversationHeaderWhenHistoryEmpty()
        {
            string result = Build(playerText: "start", conversationHistory: null);
            StringAssert.DoesNotContain("Recent conversation:", result);
        }

        [Test]
        public void Build_HighCooperationTriggersFullyPersuadedLine()
        {
            string result = Build(playerText: "Tell me.", cooperationLevel: 1f);
            StringAssert.Contains("Cooperation is 100%. The NPC is fully persuaded.", result);
        }

        [Test]
        public void Build_LowCooperationTriggersPartialCooperationLine()
        {
            string result = Build(playerText: "Tell me.", cooperationLevel: 0.3f);
            StringAssert.Contains("Cooperation is 30%.", result);
            StringAssert.Contains("may withhold sensitive facts", result);
        }

        [Test]
        public void Build_MediumCooperationClampsPercentDisplay()
        {
            // Rounds to nearest integer.
            string result = Build(playerText: "Tell me.", cooperationLevel: 0.756f);
            StringAssert.Contains("Cooperation is 76%.", result);
        }

        private static string Build(
            string playerText,
            string npcName = "Kaito",
            string systemPrompt =
                "You are {NPC}, a cyberpunk informant. Respond in English.",
            IReadOnlyList<string> conversationHistory = null,
            float cooperationLevel = 0.5f,
            bool interrogationSucceeded = false)
        {
            var ctx = new InterrogationTurnContext(
                profile: null,
                fallbackNpcName: npcName,
                fallbackSystemPrompt: systemPrompt,
                conversationHistory: conversationHistory,
                caseData: null, caseState: null, inventory: null,
                cooperationLevel: cooperationLevel,
                interrogationSucceeded: interrogationSucceeded,
                revealCaseTruthAtMaxCooperation: true,
                playerText: playerText);
            return InterrogationPromptBuilder.Build(ctx);
        }
    }
}
