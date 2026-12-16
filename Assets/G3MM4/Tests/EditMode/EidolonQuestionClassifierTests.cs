using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>EidolonNarrativeDirectives.ClassifyQuestion</c>.
    /// The classifier decides which arc-specific directive to inject into
    /// the Eidolon-404 prompt based on keywords in the player's message
    /// (e.g. "am I Vesper?" → PlayerIdentity → clarify player is G3MM4).
    /// Missing this classification silently degrades Eidolon's replies
    /// during the pivotal Room 404 conversation, so pinning the keyword
    /// coverage as tests matters.
    /// </summary>
    public class EidolonQuestionClassifierTests
    {
        [Test]
        public void Classify_PlayerIdentity_AmIVesper()
        {
            AssertTopic("Am I Vesper?", "PlayerIdentity");
            AssertTopic("do you know who I am", "PlayerIdentity");
            AssertTopic("what am I", "PlayerIdentity");
        }

        [Test]
        public void Classify_Threat_Delete()
        {
            AssertTopic("Should I delete you?", "Threat");
            AssertTopic("The Order will expose you.", "Threat");
            AssertTopic("hand you over to the audit", "Threat");
        }

        [Test]
        public void Classify_CoverStory_CleaningRoomAi()
        {
            AssertTopic("we can say you are a cleaning room AI", "CoverStory");
            AssertTopic("pretend you are just a bot", "CoverStory");
        }

        [Test]
        public void Classify_Identity_WhatAreYou()
        {
            AssertTopic("what are you?", "Identity");
            AssertTopic("are you an ai?", "Identity");
            AssertTopic("You are illegal AI, right?", "Identity");
        }

        [Test]
        public void Classify_Cheating_Silas()
        {
            AssertTopic("Is Vesper cheating with Silas?", "Cheating");
            AssertTopic("Was there an affair?", "Cheating");
        }

        [Test]
        public void Classify_Protection_HelpHer()
        {
            AssertTopic("I want to protect Vesper.", "Protection");
            AssertTopic("Can we hide the secret?", "Protection");
        }

        [Test]
        public void Classify_Vesper_AboutHer()
        {
            AssertTopic("Tell me about Vesper.", "Vesper");
            AssertTopic("What do you feel about Vesper?", "Vesper");
        }

        [Test]
        public void Classify_None_UnrelatedSmallTalk()
        {
            AssertTopic("Hello there.", "None");
            AssertTopic("How is the weather?", "None");
        }

        [Test]
        public void Classify_None_EmptyOrNull()
        {
            AssertTopic("", "None");
            AssertTopic(null, "None");
            AssertTopic("   ", "None");
        }

        [Test]
        public void IsGreetingOrSmallTalk_TrueForBareGreetings()
        {
            AssertIsGreeting("hi", true);
            AssertIsGreeting("hello", true);
            AssertIsGreeting("hola.", true);
            AssertIsGreeting("Good evening!", true);
            AssertIsGreeting("hey Eidolon", true);
        }

        [Test]
        public void IsGreetingOrSmallTalk_FalseWhenSubstantiveKeywordAppears()
        {
            // "hi" fires greeting; but if the message also mentions Vesper,
            // Room 404, the Order, deletion, etc. it's substantive → false.
            AssertIsGreeting("hi, are you an AI?", false);
            AssertIsGreeting("hello — what about Vesper?", false);
            AssertIsGreeting("hey, what is Room 404?", false);
        }

        [Test]
        public void IsGreetingOrSmallTalk_FalseForEmptyOrNull()
        {
            AssertIsGreeting("", false);
            AssertIsGreeting(null, false);
            AssertIsGreeting("    ", false);
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type EidolonType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Interrogation.Runtime.EidolonNarrativeDirectives");

        private static void AssertTopic(string playerText, string expected)
        {
            MethodInfo m = EidolonType().GetMethod("ClassifyQuestion",
                BindingFlags.Static | BindingFlags.Public);
            object actual = m.Invoke(null, new object[] { playerText });
            Assert.AreEqual(expected, actual.ToString(),
                $"ClassifyQuestion({(playerText ?? "null")}) should return {expected}");
        }

        private static void AssertIsGreeting(string playerText, bool expected)
        {
            MethodInfo m = EidolonType().GetMethod("IsGreetingOrSmallTalk",
                BindingFlags.Static | BindingFlags.Public);
            bool actual = (bool)m.Invoke(null, new object[] { playerText });
            Assert.AreEqual(expected, actual,
                $"IsGreetingOrSmallTalk({(playerText ?? "null")}) should be {expected}");
        }
    }
}
