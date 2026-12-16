using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>TranslationPromptBuilder</c>. Both templates
    /// were migrated to the PromptAsset pattern with placeholders — these
    /// tests lock in that the substitutions land correctly and the SOURCE=
    /// /TRANSLATION=/DISTRACTORS= contract survives (the parser depends on it).
    /// </summary>
    public class TranslationPromptBuilderTests
    {
        [Test]
        public void BuildFreeGeneration_ContainsRequiredSubstitutions()
        {
            string result = BuildFreeGeneration("Corporate", "Medium", attempt: 1);

            StringAssert.Contains("Topic: corporate", result);
            StringAssert.Contains("Difficulty: medium", result);
            StringAssert.Contains("about 8 words", result); // Medium → 8
            StringAssert.Contains("exactly 4 plausible Spanish words", result); // Medium → 4
            StringAssert.Contains("SOURCE=", result);
            StringAssert.Contains("TRANSLATION=", result);
            StringAssert.Contains("DISTRACTORS=", result);
        }

        [Test]
        public void BuildFreeGeneration_EasyDifficultyProducesShorterTarget()
        {
            string result = BuildFreeGeneration("Street", "Easy", attempt: 1);

            StringAssert.Contains("about 5 words", result);              // Easy → 5
            StringAssert.Contains("exactly 2 plausible Spanish", result); // Easy → 2
        }

        [Test]
        public void BuildFreeGeneration_HardDifficultyProducesLongerTarget()
        {
            string result = BuildFreeGeneration("Technical", "Hard", attempt: 1);

            StringAssert.Contains("about 12 words", result);             // Hard → 12
            StringAssert.Contains("exactly 6 plausible Spanish", result); // Hard → 6
        }

        [Test]
        public void BuildFreeGeneration_RetryReminderEmptyOnFirstAttempt()
        {
            string result = BuildFreeGeneration("Corporate", "Medium", attempt: 1,
                previousError: "should not appear", previousRaw: "should not appear");

            StringAssert.DoesNotContain("Previous attempt failed", result);
            StringAssert.DoesNotContain("should not appear", result);
        }

        [Test]
        public void BuildFreeGeneration_RetryReminderPresentOnSubsequentAttempts()
        {
            string result = BuildFreeGeneration("Corporate", "Medium", attempt: 2,
                previousError: "parse failed", previousRaw: "{malformed}");

            StringAssert.Contains("Previous attempt failed", result);
            StringAssert.Contains("Error: parse failed", result);
            StringAssert.Contains("{malformed}", result);
            StringAssert.Contains("TRANSLATION=", result);
        }

        [Test]
        public void BuildFromSource_KeepsSourceTextIntactInPrompt()
        {
            string result = BuildFromSource("The runner hacked the mainframe.",
                "Technical", "Medium", attempt: 1);

            StringAssert.Contains("SOURCE=The runner hacked the mainframe.", result);
            StringAssert.Contains("Topic tag: technical", result);
            StringAssert.Contains("Difficulty: medium", result);
            StringAssert.Contains("TRANSLATION=", result);
            StringAssert.Contains("DISTRACTORS=", result);
        }

        [Test]
        public void BuildFromSource_NormalizesMultilineSource()
        {
            // NormalizeSourceText collapses whitespace so multiline UI text
            // doesn't break the "SOURCE=" line in the prompt.
            string result = BuildFromSource("Line one.\nLine   two.\r\nLine three.",
                "Street", "Easy", attempt: 1);

            StringAssert.Contains("SOURCE=Line one. Line two. Line three.", result);
        }

        [Test]
        public void WordTargetFor_MapsDifficulty()
        {
            Assert.AreEqual(5, WordTargetFor("Easy"));
            Assert.AreEqual(8, WordTargetFor("Medium"));
            Assert.AreEqual(12, WordTargetFor("Hard"));
        }

        [Test]
        public void DistractorCountFor_MapsDifficulty()
        {
            Assert.AreEqual(2, DistractorCountFor("Easy"));
            Assert.AreEqual(4, DistractorCountFor("Medium"));
            Assert.AreEqual(6, DistractorCountFor("Hard"));
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type BuilderType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.TranslationPromptBuilder");

        private static Type TopicTagType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationGameUI+TopicTag");

        private static Type DifficultyType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationGameUI+Difficulty");

        private static string BuildFreeGeneration(
            string topicName, string difficultyName,
            int attempt = 1, string previousError = "", string previousRaw = "")
        {
            MethodInfo m = BuilderType().GetMethod("BuildFreeGeneration",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m);
            object topic = Enum.Parse(TopicTagType(), topicName);
            object diff  = Enum.Parse(DifficultyType(), difficultyName);
            return (string)m.Invoke(null,
                new object[] { topic, diff, attempt, previousError, previousRaw, null });
        }

        private static string BuildFromSource(
            string sourceText, string topicName, string difficultyName,
            int attempt = 1, string previousError = "", string previousRaw = "")
        {
            MethodInfo m = BuilderType().GetMethod("BuildFromSource",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m);
            object topic = Enum.Parse(TopicTagType(), topicName);
            object diff  = Enum.Parse(DifficultyType(), difficultyName);
            return (string)m.Invoke(null,
                new object[] { sourceText, topic, diff, attempt, previousError, previousRaw, null });
        }

        private static int WordTargetFor(string difficultyName)
        {
            MethodInfo m = BuilderType().GetMethod("WordTargetFor",
                BindingFlags.Static | BindingFlags.Public);
            object diff = Enum.Parse(DifficultyType(), difficultyName);
            return (int)m.Invoke(null, new object[] { diff });
        }

        private static int DistractorCountFor(string difficultyName)
        {
            MethodInfo m = BuilderType().GetMethod("DistractorCountFor",
                BindingFlags.Static | BindingFlags.Public);
            object diff = Enum.Parse(DifficultyType(), difficultyName);
            return (int)m.Invoke(null, new object[] { diff });
        }
    }
}
