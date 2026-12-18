using G3MM4.Speech;
using NUnit.Framework;

namespace G3MM4.Tests.Speech
{
    public class SpeechTextCleanerTests
    {
        [Test]
        public void Clean_StripsBbCodeAndEmphasis()
        {
            Assert.AreEqual("Well, detective, I was home.",
                SpeechTextCleaner.Clean("[i]Well,[/i] [color=#ff0000]detective[/color], *I* was **home**."));
            Assert.AreEqual("Click here", SpeechTextCleaner.Clean("[url=https://x.y]Click here[/url]"));
            Assert.AreEqual("Size", SpeechTextCleaner.Clean("[font_size=24]Size[/font_size]"));
        }

        [Test]
        public void Clean_KeepsBracketedWorldText()
        {
            Assert.AreEqual("File [REDACTED] by order.", SpeechTextCleaner.Clean("File [REDACTED] by order."));
        }

        [Test]
        public void Clean_CollapsesWhitespace()
        {
            Assert.AreEqual("One two three", SpeechTextCleaner.Clean("  One\n\ttwo   three \n"));
        }

        [Test]
        public void Clean_EmptyIsEmpty()
        {
            Assert.AreEqual("", SpeechTextCleaner.Clean(null));
            Assert.AreEqual("", SpeechTextCleaner.Clean("   "));
            Assert.AreEqual("", SpeechTextCleaner.Clean("[b][/b]"));
        }

        [Test]
        public void Clean_CapsAtASentenceEnd()
        {
            string text = "First sentence here. Second sentence that runs past the limit.";
            Assert.AreEqual("First sentence here.", SpeechTextCleaner.Clean(text, 30));
        }

        [Test]
        public void Clean_CapsAtAWordWhenNoSentenceEndIsNearTheLimit()
        {
            Assert.AreEqual("alpha beta", SpeechTextCleaner.Clean("alpha beta gamma delta", 13));
            Assert.AreEqual("abcdef", SpeechTextCleaner.Clean("abcdefghij", 6));
        }

        [Test]
        public void Clean_ZeroMaxMeansNoCap()
        {
            Assert.AreEqual("a b c", SpeechTextCleaner.Clean("a b c", 0));
        }
    }
}
