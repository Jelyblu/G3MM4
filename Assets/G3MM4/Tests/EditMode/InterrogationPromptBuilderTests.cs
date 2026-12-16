using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>InterrogationPromptBuilder.Build</c>. Verifies
    /// that every mandatory section of the composed prompt is present, that
    /// the placeholder <c>{NPC}</c> in the system prompt is replaced by the
    /// NPC's display name, and that recent conversation history is included
    /// with the "Recent conversation:" header.
    ///
    /// We build a real <c>InterrogationTurnContext</c> via reflection so the
    /// test asmdef doesn't need to reference the runtime code — same pattern
    /// as the other reflection-based tests.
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

        // ── Reflection helpers ───────────────────────────────────────────

        private static string Build(
            string playerText,
            string npcName = "Kaito",
            string systemPrompt =
                "You are {NPC}, a cyberpunk informant. Respond in English.",
            IReadOnlyList<string> conversationHistory = null,
            float cooperationLevel = 0.5f,
            bool interrogationSucceeded = false)
        {
            // Locate InterrogationTurnContext struct constructor with the
            // full 9-parameter signature and instantiate.
            Type ctxType = TestTypeLookup.Find(
                "G3MM4.Gameplay.Interrogation.Runtime.InterrogationTurnContext");
            var ctors = ctxType.GetConstructors();
            ConstructorInfo ctor = null;
            foreach (var c in ctors)
                if (c.GetParameters().Length == 9) { ctor = c; break; }
            Assert.NotNull(ctor, "InterrogationTurnContext should have a 9-arg constructor.");

            object ctx = ctor.Invoke(new object[]
            {
                /* profile               */ null,
                /* fallbackNpcName       */ npcName,
                /* fallbackSystemPrompt  */ systemPrompt,
                /* conversationHistory   */ conversationHistory,
                /* caseController        */ null,
                /* cooperationLevel      */ cooperationLevel,
                /* interrogationSucceeded*/ interrogationSucceeded,
                /* revealCaseTruthMax    */ true,
                /* playerText            */ playerText
            });

            Type builderType = TestTypeLookup.Find(
                "G3MM4.Gameplay.Interrogation.Runtime.InterrogationPromptBuilder");
            MethodInfo buildMethod = builderType.GetMethod("Build",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(buildMethod, "InterrogationPromptBuilder.Build should exist.");

            return (string)buildMethod.Invoke(null, new[] { ctx });
        }
    }
}
