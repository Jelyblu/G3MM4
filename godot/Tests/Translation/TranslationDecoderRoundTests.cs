using System;
using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>The decoder must always offer a way forward, failure included, and drop what it closes.</summary>
    public class TranslationDecoderRoundTests
    {
        private static TranslationPuzzle Puzzle() => new()
        {
            source_text = "The courier is late.",
            correct_words = new[] { "El", "mensajero", "llega", "tarde." },
            distractor_words = new[] { "temprano" },
        };

        private static TranslationDecoderRound Solving(TranslationPuzzle puzzle = null)
        {
            var round = new TranslationDecoderRound();
            round.BeginLoading();
            round.Start(puzzle ?? Puzzle());
            return round;
        }

        [Test]
        public void Abandon_FromEveryPhase_LeavesAnEmptyIdleRoundThatCanRequestAgain()
        {
            foreach (TranslationDecoderPhase phase in Enum.GetValues(typeof(TranslationDecoderPhase)))
            {
                var round = new TranslationDecoderRound();
                Reach(round, phase);
                Assert.AreEqual(phase, round.Phase);
                round.Abandon();
                Assert.AreEqual(TranslationDecoderPhase.Idle, round.Phase, phase.ToString());
                Assert.IsNull(round.Puzzle, phase.ToString());
                Assert.IsTrue(round.CanRequestNew, phase.ToString());
            }
        }

        [Test]
        public void APuzzleArrivingAfterAbandon_IsRefused()
        {
            var round = new TranslationDecoderRound();
            round.BeginLoading();
            round.Abandon();
            Assert.IsFalse(round.Start(Puzzle()));
            Assert.AreEqual(TranslationDecoderPhase.Idle, round.Phase);
            Assert.IsNull(round.Puzzle);
        }

        [Test]
        public void Start_OnlyAcceptsAPuzzleThatWasRequested()
        {
            var round = Solving();
            var first = round.Puzzle;
            Assert.IsFalse(round.Start(Puzzle()));
            Assert.AreSame(first, round.Puzzle);
        }

        [Test]
        public void EveryEndStateOffersSomethingBesidesClosing()
        {
            foreach (var phase in new[] { TranslationDecoderPhase.Decoded, TranslationDecoderPhase.WrongAnswer, TranslationDecoderPhase.TracedOut })
            {
                var round = new TranslationDecoderRound();
                Reach(round, phase);
                Assert.IsTrue(round.IsOver && round.CanRequestNew, phase.ToString());
            }
        }

        [Test]
        public void TimeUp_EndsTheRoundAndAllowsRetryOfTheSamePuzzle()
        {
            var puzzle = Puzzle();
            var round = Solving(puzzle);
            Assert.IsTrue(round.TimeUp());
            Assert.AreEqual(TranslationDecoderPhase.TracedOut, round.Phase);
            Assert.IsTrue(round.CanRetry);
            Assert.IsFalse(round.CanCheck);

            Assert.IsTrue(round.Retry());
            Assert.AreEqual(TranslationDecoderPhase.Solving, round.Phase);
            Assert.AreSame(puzzle, round.Puzzle);
        }

        [Test]
        public void WrongAnswer_CanBeRetried_RightAnswerCannot()
        {
            var wrong = Solving();
            Assert.IsTrue(wrong.Check(false));
            Assert.AreEqual(TranslationDecoderPhase.WrongAnswer, wrong.Phase);
            Assert.IsTrue(wrong.CanRetry);

            var right = Solving();
            Assert.IsTrue(right.Check(true));
            Assert.AreEqual(TranslationDecoderPhase.Decoded, right.Phase);
            Assert.IsFalse(right.CanRetry);
            Assert.IsFalse(right.Retry());
        }

        [Test]
        public void CheckAndTimeUp_OnlyCountOnce()
        {
            var round = Solving();
            Assert.IsTrue(round.Check(true));
            Assert.IsFalse(round.TimeUp());
            Assert.IsFalse(round.Check(false));
            Assert.AreEqual(TranslationDecoderPhase.Decoded, round.Phase);
        }

        [Test]
        public void Loading_RefusesANewRequestAndCheck()
        {
            var round = new TranslationDecoderRound();
            round.BeginLoading();
            Assert.IsFalse(round.CanRequestNew);
            Assert.IsFalse(round.CanCheck);
            Assert.IsFalse(round.TimeUp());
        }

        [Test]
        public void LoadFailed_ReturnsToIdleWithoutAPuzzle()
        {
            var round = new TranslationDecoderRound();
            round.BeginLoading();
            round.LoadFailed();
            Assert.AreEqual(TranslationDecoderPhase.Idle, round.Phase);
            Assert.IsNull(round.Puzzle);
            Assert.IsTrue(round.CanRequestNew);
        }

        [Test]
        public void Start_RejectsAPuzzleWithoutAnswerWords()
        {
            var round = new TranslationDecoderRound();
            round.BeginLoading();
            Assert.IsFalse(round.Start(new TranslationPuzzle { source_text = "x", correct_words = Array.Empty<string>() }));
            Assert.AreEqual(TranslationDecoderPhase.Idle, round.Phase);
            Assert.IsFalse(round.CanRetry);
        }

        private static void Reach(TranslationDecoderRound round, TranslationDecoderPhase phase)
        {
            switch (phase)
            {
                case TranslationDecoderPhase.Idle: round.BeginLoading(); round.LoadFailed(); break;
                case TranslationDecoderPhase.Loading: round.BeginLoading(); break;
                case TranslationDecoderPhase.Solving: round.BeginLoading(); round.Start(Puzzle()); break;
                case TranslationDecoderPhase.Decoded: Reach(round, TranslationDecoderPhase.Solving); round.Check(true); break;
                case TranslationDecoderPhase.WrongAnswer: Reach(round, TranslationDecoderPhase.Solving); round.Check(false); break;
                case TranslationDecoderPhase.TracedOut: Reach(round, TranslationDecoderPhase.Solving); round.TimeUp(); break;
            }
        }
    }
}
