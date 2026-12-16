using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>DetectivePromptBuilder</c>: the communicator
    /// prompt must carry the case, the decoded words and the answer rules
    /// (neutral Spanish, short, a nudge rather than the solution).
    /// </summary>
    public class DetectivePromptBuilderTests
    {
        private const string Ns = "G3MM4.Gameplay.Detective.";

        [Test]
        public void BuildQuestion_IncludesCaseObjectiveAndQuestion()
        {
            string prompt = BuildQuestion("NextStep", "Estoy atascado", 2,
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
            string prompt = BuildQuestion("Free", "Hola", 0, new string[0], new string[0]);
            StringAssert.Contains("neutral Spanish with no regional slang", prompt);
            StringAssert.Contains("Maximum 3 sentences", prompt);
            StringAssert.Contains("Words G3MM4 has decoded so far: none yet.", prompt);
        }

        [Test]
        public void BuildQuestion_NextStepNeverGivesTheSolution()
        {
            string prompt = BuildQuestion("NextStep", "?", 1, new string[0], new string[0]);
            StringAssert.Contains("never the full solution", prompt);
        }

        [Test]
        public void BuildBriefing_DoesNotRevealTheCulprit()
        {
            object ctx = Context("Free", "", 3, new string[0], new string[0]);
            string prompt = (string)BuilderType().GetMethod("BuildBriefing").Invoke(null, new[] { ctx });
            StringAssert.Contains("[MissionBriefing]", prompt);
            StringAssert.Contains("Case briefing: A patient vanished.", prompt);
            StringAssert.Contains("Do not reveal who is guilty", prompt);
            StringAssert.DoesNotContain("G3MM4 asks:", prompt);
        }

        [Test]
        public void BuildQuestion_NullContextReturnsEmpty()
        {
            string prompt = (string)BuilderType().GetMethod("BuildQuestion").Invoke(null, new object[] { null });
            Assert.AreEqual(string.Empty, prompt);
        }

        private static Type BuilderType() => TestTypeLookup.Find(Ns + "Runtime.DetectivePromptBuilder");

        private static string BuildQuestion(string kind, string question, int hintsLeft, string[] words, string[] meanings)
        {
            object ctx = Context(kind, question, hintsLeft, words, meanings);
            return (string)BuilderType().GetMethod("BuildQuestion").Invoke(null, new[] { ctx });
        }

        private static object Context(string kind, string question, int hintsLeft, string[] words, string[] meanings)
        {
            Type wordType = TestTypeLookup.Find(Ns + "Runtime.DetectiveWord");
            Array list = Array.CreateInstance(wordType, words.Length);
            for (int i = 0; i < words.Length; i++)
                list.SetValue(Activator.CreateInstance(wordType, words[i], meanings[i]), i);

            Type kindType = TestTypeLookup.Find(Ns + "Data.DetectiveQuestionKind");
            Type ctxType = TestTypeLookup.Find(Ns + "Runtime.DetectivePromptContext");
            ConstructorInfo ctor = ctxType.GetConstructors()[0];
            return ctor.Invoke(new object[]
            {
                "You are Marius.", "The Silent Ward", "A patient vanished.",
                "Scan the room", "Find the evidence.", list,
                Enum.Parse(kindType, kind), question, hintsLeft
            });
        }
    }
}
