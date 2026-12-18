using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>A wrong DECODE is a hint, not the end: a playtester misplaced one word and lost the whole round.</summary>
    public class TranslationDecoderHintTests
    {
        private static readonly string[] Answer = { "Activa", "el", "escudo", "antes", "del", "asalto" };

        private static TranslationDecoderRound Solving(int maxWrong = 4)
        {
            var round = new TranslationDecoderRound { MaxWrongAttempts = maxWrong };
            round.BeginLoading();
            round.Start(new TranslationPuzzle { source_text = "Activate the shield before the assault.", correct_words = Answer, distractor_words = new[] { "la" } });
            return round;
        }

        [Test]
        public void EmptySlots_SpendNoAttempt()
        {
            var round = Solving();
            var check = round.Check(new[] { "Activa", "", null, "antes", "del", "asalto" });
            Assert.AreEqual(TranslationCheckOutcome.Incomplete, check.Outcome);
            Assert.AreEqual(2, check.MissingSlots);
            Assert.AreEqual(0, round.WrongAttempts);
            Assert.IsTrue(round.IsSolving);
        }

        [Test]
        public void FirstWrongAnswer_MarksTheSlotsAndKeepsTheRoundGoing()
        {
            var round = Solving();
            var check = round.Check(new[] { "Activa", "escudo", "el", "antes", "del", "asalto" });
            Assert.AreEqual(TranslationCheckOutcome.Hint, check.Outcome);
            CollectionAssert.AreEqual(new[] { true, false, false, true, true, true }, check.Matches);
            Assert.AreEqual(-1, check.RevealIndex, "the first hint only marks");
            Assert.AreEqual(3, check.AttemptsLeft);
            Assert.IsTrue(round.IsSolving && round.CanCheck);
        }

        [Test]
        public void LaterWrongAnswers_RevealTheFirstSlotStillWrong()
        {
            var round = Solving();
            round.Check(new[] { "Activa", "escudo", "el", "antes", "la", "asalto" });
            var second = round.Check(new[] { "Activa", "escudo", "la", "antes", "el", "asalto" });
            Assert.AreEqual(1, second.RevealIndex);
            var third = round.Check(new[] { "Activa", "el", "la", "antes", "escudo", "asalto" });
            Assert.AreEqual(2, third.RevealIndex, "slots already right are skipped");
            Assert.AreEqual(1, third.AttemptsLeft);
        }

        [Test]
        public void LastWrongAnswer_EndsTheRound()
        {
            var round = Solving(maxWrong: 2);
            Assert.AreEqual(TranslationCheckOutcome.Hint, round.Check(new[] { "el", "Activa", "escudo", "antes", "del", "asalto" }).Outcome);
            var last = round.Check(new[] { "Activa", "el", "escudo", "antes", "la", "asalto" });
            Assert.AreEqual(TranslationCheckOutcome.Failed, last.Outcome);
            Assert.AreEqual(TranslationDecoderPhase.WrongAnswer, round.Phase);
            Assert.IsTrue(round.CanRetry);
        }

        [Test]
        public void RightWordsInAnotherOrder_AreToldApart()
        {
            var round = Solving();
            var reordered = round.Check(new[] { "Antes", "del", "asalto", "activa", "el", "escudo" });
            Assert.IsTrue(reordered.RightWordsWrongOrder);
            var wrongWord = round.Check(new[] { "Antes", "la", "asalto", "activa", "el", "escudo" });
            Assert.IsFalse(wrongWord.RightWordsWrongOrder);
        }

        [Test]
        public void RightAnswerAfterHints_Decodes()
        {
            var round = Solving();
            round.Check(new[] { "el", "Activa", "escudo", "antes", "del", "asalto" });
            Assert.AreEqual(TranslationCheckOutcome.Decoded, round.Check(Answer).Outcome);
            Assert.AreEqual(TranslationDecoderPhase.Decoded, round.Phase);
        }

        [Test]
        public void MaxWrongAttemptsBelowOne_StillAllowsOneTry()
        {
            var round = Solving(maxWrong: 0);
            Assert.AreEqual(TranslationCheckOutcome.Failed, round.Check(new[] { "el", "Activa", "escudo", "antes", "del", "asalto" }).Outcome);
        }

        [Test]
        public void TheSameWrongAnswerTwice_SpendsOneAttempt()
        {
            var round = Solving();
            string[] wrong = { "Activa", "escudo", "el", "antes", "del", "asalto" };
            round.Check(wrong);
            var again = round.Check(new[] { "ACTIVA", "escudo", "el", "antes", "del", "asalto" });
            Assert.AreEqual(TranslationCheckOutcome.Unchanged, again.Outcome);
            Assert.AreEqual(1, round.WrongAttempts);
            Assert.AreEqual(3, again.AttemptsLeft);
        }

        [Test]
        public void RevealFromWrongAttempt_IsTunable()
        {
            var round = Solving();
            round.RevealFromWrongAttempt = 1;
            Assert.AreEqual(1, round.Check(new[] { "Activa", "escudo", "el", "antes", "del", "asalto" }).RevealIndex);
        }

        [Test]
        public void AnAnswerShorterThanTheSlots_IsIncomplete()
        {
            var round = Solving();
            var check = round.Check(new[] { "Activa", "el" });
            Assert.AreEqual(TranslationCheckOutcome.Incomplete, check.Outcome);
            Assert.AreEqual(4, check.MissingSlots);
        }

        [Test]
        public void SameWords_CountsRepeats()
        {
            Assert.IsTrue(TranslationAnswerCheck.SameWords(new[] { "el", "EL", "a" }, new[] { "a", "el", "el" }));
            Assert.IsFalse(TranslationAnswerCheck.SameWords(new[] { "el", "a", "a" }, new[] { "a", "el", "el" }));
        }
    }
}
