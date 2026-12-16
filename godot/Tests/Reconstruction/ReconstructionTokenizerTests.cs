using System.Collections.Generic;
using G3MM4.Reconstruction;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    public class ReconstructionTokenizerTests
    {
        [Test]
        public void Tokenize_StripsEdgePunctuationAndKeepsApostrophes()
        {
            List<string> tokens = Tokenize("\"The suspect didn't break the window!\"");
            CollectionAssert.AreEqual(
                new[] { "The", "suspect", "didn't", "break", "the", "window" }, tokens);
        }

        [Test]
        public void Tokenize_CollapsesExtraWhitespace()
        {
            CollectionAssert.AreEqual(new[] { "Solace", "signed", "it" }, Tokenize("  Solace\tsigned \n it. "));
        }

        [Test]
        public void Tokenize_EmptyReturnsEmptyList()
        {
            Assert.AreEqual(0, Tokenize("   ").Count);
            Assert.AreEqual(0, Tokenize(null).Count);
        }

        [Test]
        public void SameWord_IgnoresCaseAndPunctuation()
        {
            Assert.IsTrue(SameWord("Window.", "window"));
            Assert.IsTrue(SameWord("THE", "the"));
            Assert.IsFalse(SameWord("broke", "break"));
        }

        [Test]
        public void Render_CapitalisesAndAddsFullStop()
        {
            Assert.AreEqual("The window broke the suspect.",
                Render(new List<string> { "the", "window", "broke", "the", "suspect" }));
        }

        [Test]
        public void Render_KeepsExistingQuestionMark()
        {
            Assert.AreEqual("Who signed?", Render(new List<string> { "who", "signed?" }));
        }

        [Test]
        public void Render_EmptyReturnsEmptyString()
        {
            Assert.AreEqual(string.Empty, Render(new List<string>()));
        }

        private static List<string> Tokenize(string sentence) => ReconstructionTokenizer.Tokenize(sentence);
        private static bool SameWord(string a, string b) => ReconstructionTokenizer.SameWord(a, b);
        private static string Render(List<string> words) => ReconstructionTokenizer.Render(words);
    }
}
