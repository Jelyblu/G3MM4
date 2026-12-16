using System.Collections.Generic;
using G3MM4.Reconstruction;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    public class ReconstructionEvaluatorTests
    {
        private static readonly string[] Target = { "The suspect broke the window." };

        [Test]
        public void Evaluate_ExactOrderIsCorrect()
        {
            ReconstructionResult result = Evaluate(Words("the suspect broke the window"), Target, null);
            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual(5, result.MatchedPositions);
            Assert.AreEqual(5, result.ExpectedLength);
        }

        [Test]
        public void Evaluate_SwappedSubjectAndObjectIsWrongWithPerTileFlags()
        {
            ReconstructionResult result = Evaluate(Words("the window broke the suspect"), Target, null);
            Assert.IsFalse(result.IsCorrect);
            Assert.AreEqual(3, result.MatchedPositions);
            CollectionAssert.AreEqual(new[] { true, false, true, true, false }, result.PositionMatches);
        }

        [Test]
        public void Evaluate_MissingWordIsWrong()
        {
            ReconstructionResult result = Evaluate(Words("the suspect broke the"), Target, null);
            Assert.IsFalse(result.IsCorrect);
            Assert.AreEqual(4, result.MatchedPositions);
        }

        [Test]
        public void Evaluate_ExtraWordAtEndIsWrong()
        {
            ReconstructionResult result = Evaluate(Words("the suspect broke the window glass"), Target, null);
            Assert.IsFalse(result.IsCorrect);
        }

        [Test]
        public void Evaluate_AcceptsAVariantOrder()
        {
            var accepted = new[] { "Yesterday the guard opened the door.", "The guard opened the door yesterday." };
            ReconstructionResult result = Evaluate(Words("the guard opened the door yesterday"), accepted, null);
            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual("The guard opened the door yesterday.", result.ClosestSentence);
        }

        [Test]
        public void Evaluate_ReportsTrapWordsUsed()
        {
            ReconstructionResult result = Evaluate(Words("the suspect breaked the window"), Target, new[] { "breaked", "windows" });
            Assert.IsFalse(result.IsCorrect);
            CollectionAssert.AreEqual(new[] { "breaked" }, result.TrapWordsUsed);
        }

        [Test]
        public void Evaluate_TrapListedWordThatTheSentenceNeedsIsNotATrap()
        {
            ReconstructionResult result = Evaluate(Words("the suspect broke the window"), Target, new[] { "the" });
            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual(0, result.TrapWordsUsed.Length);
        }

        [Test]
        public void Evaluate_NoAcceptedSentencesIsNeverCorrect()
        {
            ReconstructionResult result = Evaluate(Words("anything"), new string[0], null);
            Assert.IsFalse(result.IsCorrect);
            Assert.AreEqual(0, result.ExpectedLength);
        }

        private static List<string> Words(string s) => new List<string>(s.Split(' '));

        private static ReconstructionResult Evaluate(List<string> player, string[] accepted, string[] traps) =>
            ReconstructionEvaluator.Evaluate(player, accepted, traps);
    }
}
