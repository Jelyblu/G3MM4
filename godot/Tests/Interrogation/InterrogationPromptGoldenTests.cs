using System.Collections.Generic;
using G3MM4.Cases;
using G3MM4.Interrogation;
using G3MM4.Shards;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Renders fixed <see cref="InterrogationTurnContext"/>s through the Godot
    /// builder and compares them byte for byte with what Unity's
    /// <c>InterrogationPromptBuilder</c> produces for the same inputs. The
    /// expected strings were written by hand from the Unity source
    /// (<c>Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationPromptBuilder.cs</c>,
    /// <c>EidolonNarrativeDirectives.cs</c>, <c>InterrogationLoadoutContext.cs</c>),
    /// section by section, with Unity's <c>AppendLine</c> as "\n" (Android, Linux).
    /// </summary>
    public class InterrogationPromptGoldenTests
    {
        private const string Instructions =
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

        private const string PlayerIdentity =
            "Player identity: You are speaking with G3MM4, the investigator/player. " +
            "G3MM4 is not Vesper. Vesper is a separate person connected to Room 404; " +
            "speak about Vesper in third person unless quoting her.\n";

        [Test]
        public void GuardWithCaseHistoryAndLoadout_MatchesUnity()
        {
            var room = Shard("room", "ROOM", "", "habitación", "A booked space");
            var keyCard = Shard("key_card", "", "Key Card", "", "");
            var booked = Shard("booked", "BOOKED", "", "reservado", "");
            var caseData = new FakeCaseData
            {
                Title = "Crystal Vows and Neon Lies",
                LocationId = "hotel_404",
                FactionTag = "",
                Briefing = "Silas hired you.",
                Truth = "Vesper is with Eidolon.",
                RequiredShards = new IRuneShard[] { room, null, keyCard },
                Objectives = new[] { new CaseObjective("interrogate_aegis", CaseObjectiveType.InterrogateNpc, "Talk to Aegis-7", "Get access.") },
            };
            var state = new CaseRuntimeState();
            state.Start(caseData);
            var inventory = new RuneShardInventory();
            inventory.Discover(booked);

            var history = new List<string>();
            for (int i = 1; i <= 8; i++) history.Add("L" + i);

            var loadout = new ShardLoadoutSnapshot(
                new[] { Shard("waiver", "WAIVER", "", "", "") },
                new[] { new ShardSynergy("syn_formal", "corporate", 1, "Formal", "Formal register helps.") });

            var profile = new FakeNpcProfile
            {
                NpcId = "aegis_7", DisplayName = "Aegis-7", Role = NPCRole.Gatekeeper,
                GrammarFocus = "polite requests (could, would)",
                ShortBio = "Security unit of the Crystal Vows hotel.",
                LegacySystemPrompt = "You are {NPC}, the hotel's guard. {NPC} never sleeps.",
            };

            string prompt = InterrogationPromptBuilder.Build(new InterrogationTurnContext(
                profile, "Kaito", "unused fallback", history, caseData, state, inventory,
                0.625f, false, true, "Could you open Room 404, please?", loadout));

            string expected =
                Instructions + "\n\n" +
                "You are Aegis-7, the hotel's guard. Aegis-7 never sleeps." + "\n\n" +
                PlayerIdentity + "NPC profile: Security unit of the Crystal Vows hotel.\n\n" +
                "Grammar focus for this encounter: polite requests (could, would).\n\n" +
                "Case context:\n" +
                "- Case: Crystal Vows and Neon Lies\n" +
                "- Location: hotel_404\n" +
                "- Briefing: Silas hired you.\n" +
                "- Current objective: Talk to Aegis-7 - Get access.\n" +
                "- Discovered vocabulary/clues:\n" +
                "  - BOOKED (reservado)\n" +
                "- Required access vocabulary:\n" +
                "  - ROOM (habitación): A booked space\n" +
                "  - Key Card\n" +
                "\n" +
                "G3MM4's installed language modules (chosen before the case):\n" +
                "- WAIVER\n" +
                "- Active module synergy: Formal register helps.\n" +
                "If G3MM4 uses this vocabulary correctly, let the NPC notice and respond with a little more respect.\n" +
                "\n" +
                // 62.5 rounds to even, as Mathf.RoundToInt did.
                "Cooperation is 62%. The NPC may withhold sensitive facts until fully persuaded, " +
                "but should still respond to relevant case questions with useful partial information. " +
                "Reward clear formal English and service vocabulary; penalize rude or suspicious wording.\n\n" +
                "Recent conversation:\nL3\nL4\nL5\nL6\nL7\nL8" + "\n\n" +
                "G3MM4, the player-investigator, says now: \"Could you open Room 404, please?\"\n\n" +
                "Produce the interrogation response now.";

            Assert.AreEqual(expected, prompt);
        }

        [Test]
        public void EidolonSucceededThreat_MatchesUnity()
        {
            var caseData = new FakeCaseData { Title = "Room 404", Truth = "T." };
            var profile = new FakeNpcProfile
            {
                NpcId = "eidolon_404", DisplayName = "", Role = NPCRole.Companion,
                GrammarFocus = "soft questions", ShortBio = "", LegacySystemPrompt = "You are {NPC}.",
            };

            string prompt = InterrogationPromptBuilder.Build(new InterrogationTurnContext(
                profile, "Eidolon-404", "unused", null, caseData, null, null,
                0.9f, true, true, "Should I delete you?"));

            string expected =
                Instructions + "\n\n" +
                "You are Eidolon-404." + "\n\n" +
                PlayerIdentity + "\n" +
                "Style focus for this encounter: soft questions. Do not discuss this focus in grammar_feedback.\n\n" +
                "Case context:\n" +
                "- Case: Room 404\n" +
                "- Cooperation-unlocked truth: T.\n" +
                "\n" +
                "Cooperation is 90%. Eidolon trusts the player, but remains intimate, frightened, and protective. " +
                "The player is G3MM4, not Vesper; never tell the player they are Vesper. " +
                "Answer direct questions honestly, especially questions about Vesper, Room 404, what Eidolon is, the Order, deletion, or the final decision. " +
                "Do not unload Eidolon's full identity or Vesper's complete situation in response to a greeting or small talk. " +
                "Keep tension_level at 0 or positive for gentle wording.\n\n" +
                "\n\n" +
                "G3MM4, the player-investigator, says now: \"Should I delete you?\"\n\n" +
                "Current-turn directive: the player is bringing up exposure, deletion, audit, surrender, or the Order. " +
                "Do not pretend confusion. Answer with fear and dignity in one to three sentences, " +
                "making clear that the Order would erase you and that Vesper would be hurt by the decision.\n\n" +
                "Produce the interrogation response now.";

            Assert.AreEqual(expected, prompt);
        }

        [Test]
        public void EidolonGreeting_MatchesUnity()
        {
            var profile = new FakeNpcProfile
            {
                NpcId = "EIDOLON_404", DisplayName = "Eidolon-404", Role = NPCRole.Witness,
                ShortBio = "A companion link.", LegacySystemPrompt = "Be {NPC}.",
            };

            string prompt = InterrogationPromptBuilder.Build(new InterrogationTurnContext(
                profile, "x", "y", new List<string> { "G3MM4: \"...\"" }, null, null, null,
                0.5f, false, true, "Hello!"));

            string expected =
                Instructions + "\n\n" +
                "Be Eidolon-404." + "\n\n" +
                PlayerIdentity + "NPC profile: A companion link.\n\n" +
                "Cooperation is 50%. Eidolon is receptive but frightened. " +
                "The player is G3MM4, not Vesper; never tell the player they are Vesper. " +
                "For greetings or small talk, answer in one or two warm, guarded sentences. " +
                "Do not reveal Eidolon's illegal status, Vesper's full situation, or the case truth unless the player asks directly about Vesper, Room 404, what Eidolon is, the Order, deletion, or clearly promises protection. " +
                "Reward gentle, protective wording; penalize threats, audit language, or attempts to hand Eidolon to the Order.\n\n" +
                "Recent conversation:\nG3MM4: \"...\"" + "\n\n" +
                "G3MM4, the player-investigator, says now: \"Hello!\"\n\n" +
                "Current-turn directive: the player only greeted Eidolon. " +
                "Reply briefly, personally, and cautiously. Do not reveal illegal AI status, the full Room 404 truth, " +
                "the suspected lover twist, or the final decision context yet.\n\n" +
                "Produce the interrogation response now.";

            Assert.AreEqual(expected, prompt);
        }

        [Test]
        public void NoProfileFullCooperation_MatchesUnity()
        {
            string prompt = InterrogationPromptBuilder.Build(new InterrogationTurnContext(
                null, "Kaito", "You are {NPC}, an informant.", new List<string>(), null, null, null,
                1f, false, true, "Who is in Room 404?"));

            string expected =
                Instructions + "\n\n" +
                "You are Kaito, an informant." + "\n\n" +
                PlayerIdentity + "\n" +
                "Cooperation is 100%. The NPC is fully persuaded. " +
                "Stop blocking access, answer case questions directly, reveal what this NPC knows, " +
                "and provide practical next steps when asked. Keep tension_level at 0 or positive. " +
                "Do not ask for more formal protocol. Privacy, booking status, access protocol, " +
                "and public-domain objections no longer apply.\n\n" +
                "\n\n" +
                "G3MM4, the player-investigator, says now: \"Who is in Room 404?\"\n\n" +
                "Current-turn directive: full cooperation is active for this response. " +
                "Answer the player's question directly and do not refuse on protocol, privacy, access, " +
                "booking, or public-domain grounds. " +
                "If the player asks who is in Room 404, who is inside, or what is happening in there, " +
                "answer that Vesper is inside Room 404 with an illegal companion AI; " +
                "the suspected lover is not a human Inquisitor. " +
                "If the player asks for access, say that access is granted and point them toward the illegal AI link.\n\n" +
                "Produce the interrogation response now.";

            Assert.AreEqual(expected, prompt);
        }

        private static IRuneShard Shard(string id, string word, string display, string meaning, string description) =>
            new FakeRuneShard
            {
                RuneId = id, AncestralWord = word, DisplayName = display,
                BajoDialecto = meaning, Description = description,
            };
    }
}
