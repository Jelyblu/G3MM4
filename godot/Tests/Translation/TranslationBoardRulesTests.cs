using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>Where tiles go on the decoder's board: taps, swaps and the hint's reveal.</summary>
    public class TranslationBoardRulesTests
    {
        private static readonly bool[] NoneLocked = { false, false, false, false };

        [Test]
        public void FirstFreeSlot_SkipsFullAndLockedSlots()
        {
            Assert.AreEqual(2, TranslationBoardRules.FirstFreeSlot(new[] { "Activa", "", "", "" }, new[] { false, true, false, false }));
            Assert.AreEqual(-1, TranslationBoardRules.FirstFreeSlot(new[] { "a", "b" }, new[] { false, false }));
        }

        [Test]
        public void DisplacedTile_SwapsIntoAnUnlockedOriginSlot_ElseGoesToTheBank()
        {
            Assert.AreEqual(3, TranslationBoardRules.DisplacedTo(3, NoneLocked));
            Assert.AreEqual(-1, TranslationBoardRules.DisplacedTo(-1, NoneLocked), "from the bank");
            Assert.AreEqual(-1, TranslationBoardRules.DisplacedTo(1, new[] { false, true, false, false }));
        }

        [Test]
        public void RevealSource_PrefersTheBank_ThenUnlockedSlots_NeverLockedOnes()
        {
            string[] slots = { "el", "escudo", "", "el" };
            Assert.AreEqual((TranslationBoardRules.Source.Bank, 1),
                TranslationBoardRules.RevealSource("EL", new[] { "la", "el" }, slots, NoneLocked));
            Assert.AreEqual((TranslationBoardRules.Source.Slot, 3),
                TranslationBoardRules.RevealSource("el", new[] { "la" }, slots, new[] { true, false, false, false }),
                "a duplicate word is taken from the slot that is not locked");
            Assert.AreEqual((TranslationBoardRules.Source.None, -1),
                TranslationBoardRules.RevealSource("asalto", new[] { "la" }, slots, NoneLocked));
            Assert.AreEqual((TranslationBoardRules.Source.None, -1),
                TranslationBoardRules.RevealSource("", new[] { "" }, slots, NoneLocked), "an empty slot is not a tile");
        }
    }
}
