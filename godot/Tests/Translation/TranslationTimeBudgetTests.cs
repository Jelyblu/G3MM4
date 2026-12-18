using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>The tracer's time grows with the sentence (a playtester ran out of time on a 10-word signal at 30 s).</summary>
    public class TranslationTimeBudgetTests
    {
        private static TranslationPuzzle Shield() => new()
        {
            source_text = "Activate the kinetic shield before the assault begins.",
            correct_words = new[] { "Activa", "el", "escudo", "cinético", "antes", "de", "que", "comience", "el", "asalto." },
            distractor_words = new[] { "la", "escudos", "empieza", "después" },
        };

        [Test]
        public void TheShieldSignal_OnMedium_GetsAboutNinetySeconds()
        {
            // 15 + 10×6 + 2 long («cinético», «comience»)×2 + 4 distractors×2 + 54 chars×0.1
            Assert.AreEqual(92.4f, new TranslationTimeBudget().SecondsFor(Shield(), TranslationDifficulty.Medium), 0.01f);
        }

        [Test]
        public void MoreWords_MoreTime()
        {
            var budget = new TranslationTimeBudget();
            var shortOne = new TranslationPuzzle { source_text = "Run.", correct_words = new[] { "Corre." } };
            var longer = Shield();
            Assert.Greater(budget.SecondsFor(longer, TranslationDifficulty.Medium), budget.SecondsFor(shortOne, TranslationDifficulty.Medium));
        }

        [Test]
        public void LongSignals_StillScale()
        {
            var budget = new TranslationTimeBudget();
            static TranslationPuzzle Words(int n) => new()
            {
                source_text = new string('a', n * 6),
                correct_words = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat("palabra", n)),
                distractor_words = new[] { "a", "b", "c", "d" },
            };
            Assert.Greater(budget.SecondsFor(Words(40), TranslationDifficulty.Medium), budget.SecondsFor(Words(30), TranslationDifficulty.Medium));
            Assert.Greater(budget.SecondsFor(Words(43), TranslationDifficulty.Easy), budget.SecondsFor(Words(43), TranslationDifficulty.Hard));
        }

        [Test]
        public void Difficulty_ScalesTheTime()
        {
            var budget = new TranslationTimeBudget();
            float easy = budget.SecondsFor(Shield(), TranslationDifficulty.Easy);
            float medium = budget.SecondsFor(Shield(), TranslationDifficulty.Medium);
            float hard = budget.SecondsFor(Shield(), TranslationDifficulty.Hard);
            Assert.Greater(easy, medium);
            Assert.Greater(medium, hard);
        }

        [Test]
        public void TheTimeIsClamped()
        {
            var budget = new TranslationTimeBudget { MinSeconds = 45f, MaxSeconds = 100f };
            Assert.AreEqual(45f, budget.SecondsFor(new TranslationPuzzle { correct_words = new[] { "Sí." } }, TranslationDifficulty.Hard));
            var huge = new TranslationPuzzle { correct_words = new string[40], source_text = new string('a', 300) };
            Assert.AreEqual(100f, budget.SecondsFor(huge, TranslationDifficulty.Easy));
            Assert.AreEqual(45f, budget.SecondsFor(null, TranslationDifficulty.Medium));
        }

        [Test]
        public void LongWordsCountLettersOnly()
        {
            var budget = new TranslationTimeBudget { BaseSeconds = 0, SecondsPerWord = 0, ReadingSecondsPerChar = 0, MinSeconds = 0, SecondsPerLongWord = 1f };
            var p = new TranslationPuzzle { correct_words = new[] { "tarde...", "comience" } };
            Assert.AreEqual(1f, budget.SecondsFor(p, TranslationDifficulty.Medium), 0.001f);
        }
    }
}
