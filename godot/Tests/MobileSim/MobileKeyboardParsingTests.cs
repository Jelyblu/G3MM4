using System;
using G3MM4.MobileSim;
using NUnit.Framework;

namespace G3MM4.Tests.MobileSim
{
    public class MobileKeyboardLayoutParserTests
    {
        [Test]
        public void ParseRow_ReadsCharactersAndSpecialKeysWithWidths()
        {
            var keys = MobileKeyboardLayoutParser.ParseRow("{shift:1.5} z ñ , {backspace:1.5} {space:5}");
            Assert.AreEqual(6, keys.Count);
            Assert.AreEqual(MobileKeyKind.Shift, keys[0].Kind);
            Assert.AreEqual(1.5f, keys[0].Width);
            Assert.AreEqual("ñ", keys[2].Text);
            Assert.AreEqual(",", keys[3].Text);
            Assert.AreEqual(MobileKeyKind.Space, keys[5].Kind);
            Assert.AreEqual(5f, keys[5].Width);
        }

        [Test]
        public void ParseRow_EmptyRowHasNoKeys()
        {
            Assert.AreEqual(0, MobileKeyboardLayoutParser.ParseRow("   ").Count);
        }

        [Test]
        public void ParseToken_LiteralBracesAreCharacters()
        {
            Assert.AreEqual("{", MobileKeyboardLayoutParser.ParseToken("{").Text);
            Assert.AreEqual(MobileKeyKind.Character, MobileKeyboardLayoutParser.ParseToken("{}").Kind);
        }

        [Test]
        public void ParseToken_UnknownSpecialKeyIsAnError()
        {
            Assert.Throws<FormatException>(() => MobileKeyboardLayoutParser.ParseToken("{tab}"));
        }

        [Test]
        public void ParseToken_BadWidthFallsBackToOne()
        {
            Assert.AreEqual(1f, MobileKeyboardLayoutParser.ParseToken("{enter:x}").Width);
            Assert.AreEqual(1f, MobileKeyboardLayoutParser.ParseToken("{enter:-2}").Width);
        }
    }

    public class MobileSimGateTests
    {
        [TestCase(false, false, false, false, false)]
        [TestCase(true, false, false, false, true)]
        [TestCase(false, true, false, false, true)]
        [TestCase(true, true, true, false, false)]
        [TestCase(true, true, false, true, false)]
        public void ShouldRun_OnlyOnADesktopWithAScreenWhenAsked(bool setting, bool flag, bool mobile, bool headless, bool expected)
        {
            Assert.AreEqual(expected, MobileSimGate.ShouldRun(setting, flag, mobile, headless));
        }
    }

    public class MobileKeyCodesTests
    {
        [Test]
        public void ForCharacter_MapsAsciiAndLeavesTheRestToUnicode()
        {
            Assert.AreEqual((long)'A', MobileKeyCodes.ForCharacter('a'));
            Assert.AreEqual((long)'A', MobileKeyCodes.ForCharacter('A'));
            Assert.AreEqual((long)'7', MobileKeyCodes.ForCharacter('7'));
            Assert.AreEqual((long)'@', MobileKeyCodes.ForCharacter('@'));
            Assert.AreEqual(0L, MobileKeyCodes.ForCharacter('ñ'));
            Assert.AreEqual(0L, MobileKeyCodes.ForCharacter('¿'));
        }
    }
}
