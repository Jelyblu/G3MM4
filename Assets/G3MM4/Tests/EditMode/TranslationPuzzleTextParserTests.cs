using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class TranslationPuzzleTextParserTests
    {
        [Test]
        public void Parse_AcceptsEqualsTaggedOutput()
        {
            string raw =
                "SOURCE=The terminal maps the dead ends of the city.\n" +
                "TRANSLATION=El terminal traza los callejones sin salida de la ciudad.\n" +
                "DISTRACTORS=hotel, amenaza, archivo";

            object puzzle = Parse(
                raw,
                "",
                "Medium",
                "Technical");

            Assert.AreEqual("The terminal maps the dead ends of the city.", GetStringField(puzzle, "source_text"));
            Assert.AreEqual("El", GetStringArrayField(puzzle, "correct_words")[0]);
            Assert.Contains("terminal", GetStringArrayField(puzzle, "correct_words"));
            Assert.Contains("hotel", GetStringArrayField(puzzle, "distractor_words"));
        }

        [Test]
        public void Parse_AcceptsColonTaggedOutput()
        {
            string raw =
                "SOURCE: The booking trail leads to Room 404.\n" +
                "TRANSLATION: La pista de reserva lleva a la habitacion 404.\n" +
                "DISTRACTORS: cirugia, vino, contrato";

            object puzzle = Parse(
                raw,
                "",
                "Medium",
                "Corporate");

            Assert.AreEqual("The booking trail leads to Room 404.", GetStringField(puzzle, "source_text"));
            Assert.AreEqual("La", GetStringArrayField(puzzle, "correct_words")[0]);
            Assert.Contains("contrato", GetStringArrayField(puzzle, "distractor_words"));
        }

        [Test]
        public void Parse_UsesSingleUntaggedLineAsTranslationForExistingSource()
        {
            object puzzle = Parse(
                "La terminal apunta directamente a la habitacion 404.",
                "The terminal points directly to Room 404.",
                "Easy",
                "Technical");

            string[] correctWords = GetStringArrayField(puzzle, "correct_words");
            Assert.AreEqual("The terminal points directly to Room 404.", GetStringField(puzzle, "source_text"));
            Assert.AreEqual("La", correctWords[0]);
            Assert.AreEqual("404.", correctWords[correctWords.Length - 1]);
        }

        [Test]
        public void NormalizeSourceText_CollapsesWhitespaceAndCapsLength()
        {
            string source = "  One\r\n  two   three  ";
            Type parser = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationPuzzleTextParser");
            MethodInfo method = parser.GetMethod("NormalizeSourceText", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method);
            Assert.AreEqual("One two three", method.Invoke(null, new object[] { source }));
        }

        [Test]
        public void NormalizeSourceText_TruncatesAtFiveHundredChars()
        {
            string source = new string('a', 600);
            Type parser = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationPuzzleTextParser");
            MethodInfo method = parser.GetMethod("NormalizeSourceText", BindingFlags.Static | BindingFlags.Public);
            string result = (string)method.Invoke(null, new object[] { source });
            Assert.AreEqual(500, result.Length);
        }

        [Test]
        public void NormalizeSourceText_ReturnsEmptyForNullOrWhitespace()
        {
            Type parser = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationPuzzleTextParser");
            MethodInfo method = parser.GetMethod("NormalizeSourceText", BindingFlags.Static | BindingFlags.Public);
            Assert.AreEqual("", method.Invoke(null, new object[] { null }));
            Assert.AreEqual("", method.Invoke(null, new object[] { "   \r\n\t   " }));
        }

        [Test]
        public void Parse_ThrowsWhenNoTranslationTagAndNoRequestedSource()
        {
            var ex = Assert.Throws<TargetInvocationException>(() => Parse(
                "SOURCE=only the source is here.\nDISTRACTORS=uno, dos, tres",
                "",
                "Medium",
                "Corporate"));
            Assert.IsInstanceOf<FormatException>(ex.InnerException);
        }

        [Test]
        public void Parse_DedupesDistractorsAgainstCorrectWords()
        {
            // Distractors matching a correct word must be filtered out
            // so the player doesn't see the answer among the trap tiles.
            string raw =
                "SOURCE=Room 404 is booked.\n" +
                "TRANSLATION=La habitacion 404 esta reservada.\n" +
                // "La", "habitacion", "404" are correct — must NOT appear as distractors
                "DISTRACTORS=La, habitacion, 404, otro, algo";

            object puzzle = Parse(raw, "", "Medium", "Corporate");
            string[] distractors = GetStringArrayField(puzzle, "distractor_words");
            CollectionAssert.DoesNotContain(distractors, "La");
            CollectionAssert.DoesNotContain(distractors, "habitacion");
            CollectionAssert.DoesNotContain(distractors, "404");
            CollectionAssert.Contains(distractors, "otro");
            CollectionAssert.Contains(distractors, "algo");
        }

        [Test]
        public void Parse_SplitsDistractorsOnMultipleSeparators()
        {
            string raw =
                "SOURCE=Wine and cheese.\n" +
                "TRANSLATION=Vino y queso.\n" +
                "DISTRACTORS=uno, dos; tres cuatro,cinco";

            object puzzle = Parse(raw, "", "Medium", "Street");
            string[] distractors = GetStringArrayField(puzzle, "distractor_words");
            // Comma, semicolon, space are all valid separators.
            CollectionAssert.Contains(distractors, "uno");
            CollectionAssert.Contains(distractors, "dos");
            CollectionAssert.Contains(distractors, "tres");
            CollectionAssert.Contains(distractors, "cuatro");
            CollectionAssert.Contains(distractors, "cinco");
        }

        [Test]
        public void Parse_StripsMarkdownDecorationFromTaggedLines()
        {
            // Small models sometimes wrap output in bullets or asterisks
            // — the parser must tolerate that and still recover the value.
            string raw =
                "- SOURCE=The corp signed the contract.\n" +
                "- TRANSLATION=La corpo firmo el contrato.\n" +
                "- DISTRACTORS=uno, dos, tres";

            object puzzle = Parse(raw, "", "Medium", "Corporate");
            Assert.AreEqual("The corp signed the contract.", GetStringField(puzzle, "source_text"));
        }

        [Test]
        public void Parse_StripsQuoteWrappingFromTaggedValues()
        {
            // Models sometimes wrap the value in quotes/backticks.
            string raw =
                "SOURCE=\"quoted source\"\n" +
                "TRANSLATION=\"traduccion citada\"\n" +
                "DISTRACTORS=`a`, `b`";

            object puzzle = Parse(raw, "", "Medium", "Street");
            Assert.AreEqual("quoted source", GetStringField(puzzle, "source_text"));
            Assert.AreEqual("traduccion", GetStringArrayField(puzzle, "correct_words")[0]);
        }

        [Test]
        public void Parse_UsesFallbackSourceWhenAbsent()
        {
            // When SOURCE is missing AND requestedSource is empty, the
            // parser uses "Intercepted text" so the UI always has a title.
            string raw = "TRANSLATION=solo la traduccion.";
            object puzzle = Parse(raw, "", "Easy", "Street");
            Assert.AreEqual("Intercepted text", GetStringField(puzzle, "source_text"));
        }

        [Test]
        public void Parse_KeepsCategoryAndDifficultyAsLowercase()
        {
            string raw =
                "SOURCE=A short line.\n" +
                "TRANSLATION=Una linea corta.\n" +
                "DISTRACTORS=uno, dos";

            object puzzle = Parse(raw, "", "Hard", "Medical");
            Assert.AreEqual("hard", GetStringField(puzzle, "difficulty"));
            Assert.AreEqual("medical", GetStringField(puzzle, "topic_tag"));
        }

        private static object Parse(string raw, string source, string difficultyName, string topicName)
        {
            Type parser = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationPuzzleTextParser");
            Type uiType = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationGameUI");
            Type difficultyType = uiType.GetNestedType("Difficulty", BindingFlags.Public);
            Type topicType = uiType.GetNestedType("TopicTag", BindingFlags.Public);
            object difficulty = Enum.Parse(difficultyType, difficultyName);
            object topic = Enum.Parse(topicType, topicName);

            MethodInfo method = parser.GetMethod("Parse", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method);
            return method.Invoke(null, new[] { raw, source, difficulty, topic });
        }

        private static string GetStringField(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName);
            Assert.NotNull(field);
            return (string)field.GetValue(target);
        }

        private static string[] GetStringArrayField(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName);
            Assert.NotNull(field);
            return (string[])field.GetValue(target);
        }
    }
}
