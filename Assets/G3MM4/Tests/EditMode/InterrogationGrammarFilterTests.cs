using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>InterrogationGrammarFilter.ForDisplay</c>.
    /// This filter guards the "grammar_feedback" field of the LLM response
    /// so we only surface actual English corrections to the player. Small
    /// models sometimes praise the NPC's own tone or roleplay quality —
    /// those must be silently dropped so the player isn't confused by
    /// meta-commentary about the response instead of a correction to
    /// their own English.
    /// </summary>
    public class InterrogationGrammarFilterTests
    {
        // ── Grammar corrections pass through ─────────────────────────────

        [Test]
        public void ForDisplay_KeepsExplicitCorrection_UseInsteadOf()
        {
            Assert.AreEqual(
                "Use 'could you' instead of 'can you me'.",
                Filter("Use 'could you' instead of 'can you me'.", eidolonActive: false));
        }

        [Test]
        public void ForDisplay_KeepsExplicitCorrection_TryPrefix()
        {
            Assert.AreEqual(
                "Try: I have 25 years → I am 25 years old.",
                Filter("Try: I have 25 years → I am 25 years old.", eidolonActive: false));
        }

        [Test]
        public void ForDisplay_KeepsExplicitCorrection_YouWrote()
        {
            Assert.AreEqual(
                "You wrote 'informations' — it should be 'information'.",
                Filter("You wrote 'informations' — it should be 'information'.", eidolonActive: false));
        }

        // ── Meta-commentary is dropped for all NPCs ──────────────────────

        [Test]
        public void ForDisplay_DropsResponseSuccessfullyMeta()
        {
            Assert.AreEqual("",
                Filter("The response successfully conveys guarded warmth.", eidolonActive: false));
        }

        [Test]
        public void ForDisplay_DropsCharacterProfileMeta()
        {
            Assert.AreEqual("",
                Filter("Aligns with the character profile of a suspicious informant.", eidolonActive: false));
        }

        [Test]
        public void ForDisplay_DropsRoleplayMeta()
        {
            Assert.AreEqual("",
                Filter("Strong roleplay quality, in-character throughout.", eidolonActive: false));
        }

        // ── Eidolon-specific stricter filter ─────────────────────────────

        [Test]
        public void ForDisplay_EidolonKeepsExplicitCorrection()
        {
            Assert.AreEqual(
                "Use 'could you' instead of 'can you me'.",
                Filter("Use 'could you' instead of 'can you me'.", eidolonActive: true));
        }

        [Test]
        public void ForDisplay_EidolonDropsVagueFeedback()
        {
            // Eidolon uses grammar_feedback less predictably — the filter
            // requires an explicit correction-shaped string; vague comments
            // are dropped even if they aren't obviously meta-commentary.
            Assert.AreEqual("",
                Filter("Your input is fine.", eidolonActive: true));
        }

        [Test]
        public void ForDisplay_EidolonKeepsCorrectionWithGrammarKeyword()
        {
            Assert.AreEqual(
                "The word order should be 'do you know'.",
                Filter("The word order should be 'do you know'.", eidolonActive: true));
        }

        // ── Empty / null handling ────────────────────────────────────────

        [Test]
        public void ForDisplay_ReturnsEmptyForNull()
        {
            Assert.AreEqual("", Filter(null, eidolonActive: false));
        }

        [Test]
        public void ForDisplay_ReturnsEmptyForWhitespace()
        {
            Assert.AreEqual("", Filter("   \n\t  ", eidolonActive: false));
        }

        [Test]
        public void ForDisplay_TrimsSurroundingWhitespace()
        {
            Assert.AreEqual(
                "Use 'could you' instead of 'can'.",
                Filter("   Use 'could you' instead of 'can'.   ", eidolonActive: false));
        }

        // ── Reflection helper ────────────────────────────────────────────

        private static string Filter(string rawFeedback, bool eidolonActive)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Interrogation.Runtime.InterrogationGrammarFilter");
            MethodInfo method = type.GetMethod("ForDisplay",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method, "InterrogationGrammarFilter.ForDisplay should exist.");
            return (string)method.Invoke(null, new object[] { rawFeedback, eidolonActive });
        }
    }
}
