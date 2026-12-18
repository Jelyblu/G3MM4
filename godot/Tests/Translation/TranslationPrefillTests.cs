using System;
using System.Linq;
using G3MM4.Translation;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class TranslationPrefillTests
    {
        private readonly TranslationPrefill _prefill = new();

        [TestCase(4, TranslationDifficulty.Easy, 3)]
        [TestCase(4, TranslationDifficulty.Medium, 2)]
        [TestCase(4, TranslationDifficulty.Hard, 1)]
        [TestCase(8, TranslationDifficulty.Easy, 6)]
        [TestCase(8, TranslationDifficulty.Medium, 4)]
        [TestCase(8, TranslationDifficulty.Hard, 2)]
        [TestCase(5, TranslationDifficulty.Easy, 4)]   // 3.75
        [TestCase(5, TranslationDifficulty.Medium, 2)] // 2.5: a tie rounds down
        [TestCase(5, TranslationDifficulty.Hard, 1)]   // 1.25
        [TestCase(3, TranslationDifficulty.Hard, 1)]   // 0.75
        [TestCase(2, TranslationDifficulty.Hard, 0)]   // 0.5
        public void CountFor_IsTheShareOfTheSlots(int slots, TranslationDifficulty difficulty, int expected) =>
            Assert.That(_prefill.CountFor(slots, difficulty), Is.EqualTo(expected));

        [TestCase(2, TranslationDifficulty.Easy, 1)]
        [TestCase(3, TranslationDifficulty.Easy, 2)]
        [TestCase(1, TranslationDifficulty.Easy, 0)]
        [TestCase(0, TranslationDifficulty.Easy, 0)]
        public void CountFor_AlwaysLeavesOneSlotEmpty(int slots, TranslationDifficulty difficulty, int expected) =>
            Assert.That(_prefill.CountFor(slots, difficulty), Is.EqualTo(expected));

        [Test]
        public void CountFor_LeavesOneEmptyEvenWhenTheShareIsEverything()
        {
            var all = new TranslationPrefill { Easy = 1f };
            Assert.That(all.CountFor(6, TranslationDifficulty.Easy), Is.EqualTo(5));
        }

        [Test]
        public void PickSlots_GivesDistinctInRangeIndicesOfTheRightCount()
        {
            var rng = new Random(7);
            for (int run = 0; run < 50; run++)
            {
                var picked = _prefill.PickSlots(9, TranslationDifficulty.Easy, rng);
                Assert.That(picked, Has.Count.EqualTo(7));
                Assert.That(picked, Is.Unique.And.Ordered);
                Assert.That(picked.All(i => i >= 0 && i < 9), Is.True);
            }
        }

        [Test]
        public void PickSlots_VariesBetweenRounds()
        {
            var rng = new Random(3);
            var first = _prefill.PickSlots(10, TranslationDifficulty.Medium, rng);
            bool differs = Enumerable.Range(0, 20).Any(_ => !_prefill.PickSlots(10, TranslationDifficulty.Medium, rng).SequenceEqual(first));
            Assert.That(differs, Is.True);
        }
    }
}
