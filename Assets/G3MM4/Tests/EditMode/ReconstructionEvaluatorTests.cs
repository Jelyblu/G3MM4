using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class ReconstructionEvaluatorTests
    {
        private static readonly string[] Target = { "The suspect broke the window." };

        [Test]
        public void Evaluate_ExactOrderIsCorrect()
        {
            object result = Evaluate(Words("the suspect broke the window"), Target, null);
            Assert.IsTrue(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual(5, Get<int>(result, "MatchedPositions"));
            Assert.AreEqual(5, Get<int>(result, "ExpectedLength"));
        }

        [Test]
        public void Evaluate_SwappedSubjectAndObjectIsWrongWithPerTileFlags()
        {
            object result = Evaluate(Words("the window broke the suspect"), Target, null);
            Assert.IsFalse(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual(3, Get<int>(result, "MatchedPositions"));
            CollectionAssert.AreEqual(new[] { true, false, true, true, false }, Get<bool[]>(result, "PositionMatches"));
        }

        [Test]
        public void Evaluate_MissingWordIsWrong()
        {
            object result = Evaluate(Words("the suspect broke the"), Target, null);
            Assert.IsFalse(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual(4, Get<int>(result, "MatchedPositions"));
        }

        [Test]
        public void Evaluate_ExtraWordAtEndIsWrong()
        {
            object result = Evaluate(Words("the suspect broke the window glass"), Target, null);
            Assert.IsFalse(Get<bool>(result, "IsCorrect"));
        }

        [Test]
        public void Evaluate_AcceptsAVariantOrder()
        {
            var accepted = new[] { "Yesterday the guard opened the door.", "The guard opened the door yesterday." };
            object result = Evaluate(Words("the guard opened the door yesterday"), accepted, null);
            Assert.IsTrue(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual("The guard opened the door yesterday.", Get<string>(result, "ClosestSentence"));
        }

        [Test]
        public void Evaluate_ReportsTrapWordsUsed()
        {
            object result = Evaluate(Words("the suspect breaked the window"), Target, new[] { "breaked", "windows" });
            Assert.IsFalse(Get<bool>(result, "IsCorrect"));
            CollectionAssert.AreEqual(new[] { "breaked" }, Get<string[]>(result, "TrapWordsUsed"));
        }

        [Test]
        public void Evaluate_TrapListedWordThatTheSentenceNeedsIsNotATrap()
        {
            object result = Evaluate(Words("the suspect broke the window"), Target, new[] { "the" });
            Assert.IsTrue(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual(0, Get<string[]>(result, "TrapWordsUsed").Length);
        }

        [Test]
        public void Evaluate_NoAcceptedSentencesIsNeverCorrect()
        {
            object result = Evaluate(Words("anything"), new string[0], null);
            Assert.IsFalse(Get<bool>(result, "IsCorrect"));
            Assert.AreEqual(0, Get<int>(result, "ExpectedLength"));
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static List<string> Words(string s) => new List<string>(s.Split(' '));

        private static object Evaluate(List<string> player, string[] accepted, string[] traps)
        {
            Type t = TestTypeLookup.Find("G3MM4.Gameplay.Reconstruction.Runtime.ReconstructionEvaluator");
            MethodInfo m = t.GetMethod("Evaluate", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m, "ReconstructionEvaluator.Evaluate should exist.");
            return m.Invoke(null, new object[] { player, accepted, traps });
        }

        private static T Get<T>(object result, string property)
        {
            PropertyInfo p = result.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public);
            Assert.NotNull(p, $"ReconstructionResult.{property} should exist.");
            return (T)p.GetValue(result);
        }
    }
}
