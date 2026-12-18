using G3MM4.MobileSim;
using NUnit.Framework;

namespace G3MM4.Tests.MobileSim
{
    public class MobileKeyboardStateTests
    {
        private static readonly MobileKey Shift = new MobileKey(MobileKeyKind.Shift);
        private static readonly MobileKey Accent = new MobileKey(MobileKeyKind.Accent);
        private static readonly MobileKey Layer = new MobileKey(MobileKeyKind.Layer);
        private static readonly MobileKey Space = new MobileKey(MobileKeyKind.Space);
        private static readonly MobileKey Backspace = new MobileKey(MobileKeyKind.Backspace);
        private static readonly MobileKeyLabels L = new MobileKeyLabels { Shift = "Mayús", ShiftLocked = "MAYÚS", ToSymbols = "?123", ToLetters = "ABC" };

        private static string Type(MobileKeyboardState s, params MobileKey[] keys)
        {
            string text = "";
            double t = 0;
            foreach (var k in keys)
            {
                var o = s.Press(k, t += 1.0);
                if (o.Kind == MobileKeyOutputKind.Text) text += o.Text;
                if (o.Kind == MobileKeyOutputKind.Backspace && text.Length > 0) text = text[..^1];
            }
            return text;
        }

        private static MobileKey C(string c) => MobileKey.Char(c);

        [Test]
        public void Letters_TypeLowerCaseByDefault()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("ñu", Type(s, C("ñ"), C("u")));
        }

        [Test]
        public void ShiftOnce_CapitalizesOneLetterOnly()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("Ñu", Type(s, Shift, C("ñ"), C("u")));
            Assert.AreEqual(MobileShiftMode.Off, s.Shift);
        }

        [Test]
        public void ShiftDoubleTap_LocksCapsUntilTappedAgain()
        {
            var s = new MobileKeyboardState();
            s.Press(Shift, 10.0);
            s.Press(Shift, 10.2);
            Assert.AreEqual(MobileShiftMode.Locked, s.Shift);
            Assert.AreEqual("AB", Type(s, C("a"), C("b")));
            s.Press(Shift, 20.0);
            Assert.AreEqual(MobileShiftMode.Off, s.Shift);
        }

        [Test]
        public void ShiftSlowSecondTap_TurnsItOff()
        {
            var s = new MobileKeyboardState();
            s.Press(Shift, 10.0);
            s.Press(Shift, 11.0);
            Assert.AreEqual(MobileShiftMode.Off, s.Shift);
        }

        [Test]
        public void Accent_ComposesEveryVowel()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("áéíóú", Type(s, Accent, C("a"), Accent, C("e"), Accent, C("i"), Accent, C("o"), Accent, C("u")));
        }

        [Test]
        public void AccentTwice_GivesDiaeresisOnU()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("ü", Type(s, Accent, Accent, C("u")));
            Assert.AreEqual(MobileAccentMode.None, s.Accent);
        }

        [Test]
        public void AccentThreeTimes_CancelsIt()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("a", Type(s, Accent, Accent, Accent, C("a")));
        }

        [Test]
        public void Accent_WithShiftGivesUpperCaseAccentedVowel()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("Á", Type(s, Shift, Accent, C("a")));
        }

        [Test]
        public void Accent_OnConsonantIsDropped()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("n", Type(s, Accent, C("n")));
            Assert.AreEqual(MobileAccentMode.None, s.Accent);
        }

        [Test]
        public void Accent_ThenSpaceTypesTheAccentMark()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("´", Type(s, Accent, Space));
        }

        [Test]
        public void Backspace_CancelsAPendingAccentBeforeDeleting()
        {
            var s = new MobileKeyboardState();
            s.Press(Accent, 0);
            Assert.AreEqual(MobileKeyOutputKind.None, s.Press(Backspace, 1).Kind);
            Assert.AreEqual(MobileAccentMode.None, s.Accent);
            Assert.AreEqual(MobileKeyOutputKind.Backspace, s.Press(Backspace, 2).Kind);
        }

        [Test]
        public void Backspace_EmitsBackspace()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual(MobileKeyOutputKind.Backspace, s.Press(Backspace, 0).Kind);
        }

        [Test]
        public void Layer_SymbolsIgnoreShiftAndKeepIt()
        {
            var s = new MobileKeyboardState();
            s.Press(Shift, 0);
            s.Press(Layer, 1);
            Assert.AreEqual(MobileKeyboardLayer.Symbols, s.Layer);
            Assert.AreEqual("¿", s.Press(C("¿"), 2).Text);
            Assert.AreEqual(MobileShiftMode.Once, s.Shift);
            s.Press(Layer, 3);
            Assert.AreEqual("Q", s.Press(C("q"), 4).Text);
        }

        [Test]
        public void Layer_ClearsPendingAccent()
        {
            var s = new MobileKeyboardState();
            s.Press(Accent, 0);
            s.Press(Layer, 1);
            Assert.AreEqual(MobileAccentMode.None, s.Accent);
        }

        [Test]
        public void EnterAndHide_AreTheirOwnOutputs()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual(MobileKeyOutputKind.Enter, s.Press(new MobileKey(MobileKeyKind.Enter), 0).Kind);
            Assert.AreEqual(MobileKeyOutputKind.Hide, s.Press(new MobileKey(MobileKeyKind.Hide), 0).Kind);
        }

        [Test]
        public void Labels_FollowShiftLayerAndAccent()
        {
            var s = new MobileKeyboardState();
            Assert.AreEqual("ñ", s.LabelFor(C("ñ"), L));
            Assert.AreEqual("?123", s.LabelFor(Layer, L));
            s.Press(Shift, 0);
            Assert.AreEqual("Ñ", s.LabelFor(C("ñ"), L));
            Assert.IsTrue(s.IsEngaged(Shift));
            s.Press(Shift, 0.1);
            Assert.AreEqual("MAYÚS", s.LabelFor(Shift, L));
            s.Press(Accent, 1);
            s.Press(Accent, 2);
            Assert.AreEqual("¨", s.LabelFor(Accent, L));
            s.Press(Layer, 3);
            Assert.AreEqual("ABC", s.LabelFor(Layer, L));
            Assert.AreEqual("1", s.LabelFor(C("1"), L));
        }

        [Test]
        public void Reset_ReturnsToLowerCaseLetters()
        {
            var s = new MobileKeyboardState();
            s.Press(Shift, 0);
            s.Press(Layer, 1);
            s.Press(Accent, 2);
            s.Reset();
            Assert.AreEqual(MobileShiftMode.Off, s.Shift);
            Assert.AreEqual(MobileKeyboardLayer.Letters, s.Layer);
            Assert.AreEqual(MobileAccentMode.None, s.Accent);
        }
    }
}
