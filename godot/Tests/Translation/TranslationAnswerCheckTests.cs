using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>Scoring rules split out of Unity's <c>TranslationAnswerEvaluator</c>.</summary>
    public class TranslationAnswerCheckTests
    {
        private static readonly string[] Correct = { "El", "corredor", "hackeó", "el", "servidor" };

        [Test]
        public void IsAnswerCorrect_IgnoresCase()
        {
            Assert.IsTrue(TranslationAnswerCheck.IsAnswerCorrect(new[] { "el", "CORREDOR", "hackeó", "El", "servidor" }, Correct));
        }

        [Test]
        public void IsAnswerCorrect_FailsOnMissingOrExtraWords()
        {
            Assert.IsFalse(TranslationAnswerCheck.IsAnswerCorrect(new[] { "El", "corredor", "hackeó", "el" }, Correct));
            Assert.IsFalse(TranslationAnswerCheck.IsAnswerCorrect(new[] { "El", "corredor", "hackeó", "el", "servidor", "ayer" }, Correct));
        }

        [Test]
        public void AnswerMatches_FlagsEachPosition()
        {
            CollectionAssert.AreEqual(new[] { true, false, false, true, true, false },
                TranslationAnswerCheck.AnswerMatches(new[] { "el", "hackeó", "corredor", "el", "servidor", "ayer" }, Correct));
        }

        [Test]
        public void BankMatches_LeftoverDistractorIsRight_LeftoverAnswerWordIsWrong()
        {
            CollectionAssert.AreEqual(new[] { true, false },
                TranslationAnswerCheck.BankMatches(new[] { "ayer", "Servidor" }, Correct));
        }
    }
}
