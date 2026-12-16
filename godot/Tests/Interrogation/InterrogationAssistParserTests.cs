using System;
using System.Collections.Generic;
using G3MM4.Interrogation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>
    /// <c>InterrogationAssistParser</c> and <c>InterrogationAssistPromptBuilder</c>.
    /// Unity called them through reflection and unwrapped TargetInvocationException;
    /// here the FormatException is asserted directly.
    /// </summary>
    public class InterrogationAssistParserTests
    {
        [Test]
        public void ParsePhrases_ReturnsGoodFirstThenWrongLines()
        {
            var options = InterrogationAssistParser.ParsePhrases(
                "GOOD=Where were you last night?\nWRONG1=Where you was last night?\nWRONG2=Talk now or else.");

            Assert.AreEqual(3, options.Count);
            Assert.AreEqual("Where were you last night?", options[0].Text);
            Assert.IsTrue(options[0].IsGood);
            Assert.IsFalse(options[1].IsGood);
            Assert.IsFalse(options[2].IsGood);
        }

        [Test]
        public void ParsePhrases_ToleratesBulletsQuotesAndCase()
        {
            var options = InterrogationAssistParser.ParsePhrases(
                "Here you go:\n- good = \"Who hired you?\"\n* Wrong1=Who hire you?\n");

            Assert.AreEqual(2, options.Count);
            Assert.AreEqual("Who hired you?", options[0].Text);
        }

        [Test]
        public void ParsePhrases_ThrowsWithoutGoodLine()
        {
            Assert.Throws<FormatException>(() => InterrogationAssistParser.ParsePhrases("WRONG1=a\nWRONG2=b"));
        }

        [Test]
        public void ParsePhrases_DropsWrongLineIdenticalToGood()
        {
            Assert.Throws<FormatException>(() => InterrogationAssistParser.ParsePhrases("GOOD=Hi.\nWRONG1=hi."));
        }

        [Test]
        public void ParseWords_SplitsDedupesStripsPunctuationAndCaps()
        {
            var words = InterrogationAssistParser.ParseWords("WORDS=Who, did, you, see?, who, the vault, guard", 4);
            CollectionAssert.AreEqual(new[] { "Who", "did", "you", "see" }, words);
        }

        [Test]
        public void ParseWords_ThrowsWithoutWordsLine()
        {
            Assert.Throws<FormatException>(() => InterrogationAssistParser.ParseWords("who, did, you", 10));
        }

        [Test]
        public void BuildPhraseOptions_FillsNpcAndOpeningHistory()
        {
            string prompt = InterrogationAssistPromptBuilder.BuildPhraseOptions("Aegis-7", "", new List<string>(), 1, null);

            StringAssert.Contains("interrogating Aegis-7", prompt);
            StringAssert.Contains("opening line", prompt);
            StringAssert.Contains("GOOD=", prompt);
            StringAssert.DoesNotContain("{", prompt);
        }

        [Test]
        public void FormatHistory_KeepsOnlyTheLastLines()
        {
            var history = new List<string>();
            for (int i = 0; i < 10; i++) history.Add("line" + i);

            string text = InterrogationAssistPromptBuilder.FormatHistory(history);

            StringAssert.DoesNotContain("line3", text);
            StringAssert.Contains("line4", text);
            StringAssert.Contains("line9", text);
        }
    }
}
