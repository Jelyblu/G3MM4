using G3MM4.Detective;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Detective
{
    /// <summary>
    /// Behavior tests for <c>DetectivePromptBuilder</c>: the communicator
    /// prompt must carry the case, the decoded words and the answer rules
    /// (neutral Spanish, short, a nudge rather than the solution).
    /// </summary>
    public class DetectivePromptBuilderTests
    {
        [Test]
        public void BuildQuestion_IncludesCaseObjectiveAndQuestion()
        {
            string prompt = BuildQuestion(DetectiveQuestionKind.NextStep, "Estoy atascado", 2,
                new[] { "scalpel" }, new[] { "bisturí" });

            StringAssert.Contains("[DetectiveHint]", prompt);
            StringAssert.Contains("Case: The Silent Ward", prompt);
            StringAssert.Contains("Current objective: Scan the room - Find the evidence.", prompt);
            StringAssert.Contains("- scalpel = bisturí", prompt);
            StringAssert.Contains("G3MM4 asks: Estoy atascado", prompt);
            StringAssert.Contains("Questions G3MM4 can still ask after this one: 2", prompt);
        }

        [Test]
        public void BuildQuestion_AsksForShortNeutralSpanish()
        {
            string prompt = BuildQuestion(DetectiveQuestionKind.Free, "Hola", 0, new string[0], new string[0]);
            StringAssert.Contains("neutral Spanish with no regional slang", prompt);
            StringAssert.Contains("Maximum 3 sentences", prompt);
            StringAssert.Contains("Words G3MM4 has decoded so far: none yet.", prompt);
        }

        [Test]
        public void BuildQuestion_NextStepNeverGivesTheSolution()
        {
            string prompt = BuildQuestion(DetectiveQuestionKind.NextStep, "?", 1, new string[0], new string[0]);
            StringAssert.Contains("never the full solution", prompt);
        }

        [Test]
        public void BuildBriefing_DoesNotRevealTheCulprit()
        {
            var ctx = Context(DetectiveQuestionKind.Free, "", 3, new string[0], new string[0]);
            string prompt = DetectivePromptBuilder.BuildBriefing(ctx);
            StringAssert.Contains("[MissionBriefing]", prompt);
            StringAssert.Contains("Case briefing: A patient vanished.", prompt);
            StringAssert.Contains("Do not reveal who is guilty", prompt);
            StringAssert.DoesNotContain("G3MM4 asks:", prompt);
        }

        [Test]
        public void BuildQuestion_NullContextReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, DetectivePromptBuilder.BuildQuestion(null));
        }

        private static string BuildQuestion(DetectiveQuestionKind kind, string question, int hintsLeft,
            string[] words, string[] meanings) =>
            DetectivePromptBuilder.BuildQuestion(Context(kind, question, hintsLeft, words, meanings));

        private static DetectivePromptContext Context(DetectiveQuestionKind kind, string question, int hintsLeft,
            string[] words, string[] meanings)
        {
            var list = new DetectiveWord[words.Length];
            for (int i = 0; i < words.Length; i++)
                list[i] = new DetectiveWord(words[i], meanings[i]);

            return new DetectivePromptContext(
                "You are Marius.", "The Silent Ward", "A patient vanished.",
                "Scan the room", "Find the evidence.", list,
                kind, question, hintsLeft);
        }
    }
}
