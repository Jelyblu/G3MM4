using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class InterrogationAssistParserTests
    {
        private const string ParserType = "G3MM4.Gameplay.Interrogation.Runtime.InterrogationAssistParser";
        private const string BuilderType = "G3MM4.Gameplay.Interrogation.Runtime.InterrogationAssistPromptBuilder";

        [Test]
        public void ParsePhrases_ReturnsGoodFirstThenWrongLines()
        {
            var options = Phrases("GOOD=Where were you last night?\nWRONG1=Where you was last night?\nWRONG2=Talk now or else.");
            Assert.AreEqual(3, options.Count);
            Assert.AreEqual("Where were you last night?", Text(options[0]));
            Assert.IsTrue(IsGood(options[0]));
            Assert.IsFalse(IsGood(options[1]));
            Assert.IsFalse(IsGood(options[2]));
        }

        [Test]
        public void ParsePhrases_ToleratesBulletsQuotesAndCase()
        {
            var options = Phrases("Here you go:\n- good = \"Who hired you?\"\n* Wrong1=Who hire you?\n");
            Assert.AreEqual(2, options.Count);
            Assert.AreEqual("Who hired you?", Text(options[0]));
        }

        [Test]
        public void ParsePhrases_ThrowsWithoutGoodLine()
        {
            var ex = Assert.Throws<TargetInvocationException>(() => Phrases("WRONG1=a\nWRONG2=b"));
            Assert.IsInstanceOf<FormatException>(ex.InnerException);
        }

        [Test]
        public void ParsePhrases_DropsWrongLineIdenticalToGood()
        {
            var ex = Assert.Throws<TargetInvocationException>(() => Phrases("GOOD=Hi.\nWRONG1=hi."));
            Assert.IsInstanceOf<FormatException>(ex.InnerException);
        }

        [Test]
        public void ParseWords_SplitsDedupesStripsPunctuationAndCaps()
        {
            var words = Words("WORDS=Who, did, you, see?, who, the vault, guard", 4);
            CollectionAssert.AreEqual(new[] { "Who", "did", "you", "see" }, words);
        }

        [Test]
        public void ParseWords_ThrowsWithoutWordsLine()
        {
            var ex = Assert.Throws<TargetInvocationException>(() => Words("who, did, you", 10));
            Assert.IsInstanceOf<FormatException>(ex.InnerException);
        }

        [Test]
        public void BuildPhraseOptions_FillsNpcAndOpeningHistory()
        {
            var method = TestTypeLookup.Find(BuilderType).GetMethod("BuildPhraseOptions");
            string prompt = (string)method.Invoke(null, new object[] { "Aegis-7", "", new List<string>(), 1, null });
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
            var method = TestTypeLookup.Find(BuilderType).GetMethod("FormatHistory");
            string text = (string)method.Invoke(null, new object[] { history });
            StringAssert.DoesNotContain("line3", text);
            StringAssert.Contains("line4", text);
            StringAssert.Contains("line9", text);
        }

        private static IList Phrases(string raw) =>
            (IList)TestTypeLookup.Find(ParserType).GetMethod("ParsePhrases").Invoke(null, new object[] { raw });

        private static List<string> Words(string raw, int max) =>
            (List<string>)TestTypeLookup.Find(ParserType).GetMethod("ParseWords").Invoke(null, new object[] { raw, max });

        private static string Text(object option) => (string)option.GetType().GetField("Text").GetValue(option);
        private static bool IsGood(object option) => (bool)option.GetType().GetField("IsGood").GetValue(option);
    }
}
