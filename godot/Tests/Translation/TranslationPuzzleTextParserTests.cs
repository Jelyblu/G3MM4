using System;
using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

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

            TranslationPuzzle puzzle = Parse(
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

            TranslationPuzzle puzzle = Parse(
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
            TranslationPuzzle puzzle = Parse(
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
            Assert.AreEqual("One two three", TranslationPuzzleTextParser.NormalizeSourceText(source));
        }

        [Test]
        public void NormalizeSourceText_TruncatesAtFiveHundredChars()
        {
            string source = new string('a', 600);
            string result = TranslationPuzzleTextParser.NormalizeSourceText(source);
            Assert.AreEqual(500, result.Length);
        }

        [Test]
        public void NormalizeSourceText_ReturnsEmptyForNullOrWhitespace()
        {
            Assert.AreEqual("", TranslationPuzzleTextParser.NormalizeSourceText(null));
            Assert.AreEqual("", TranslationPuzzleTextParser.NormalizeSourceText("   \r\n\t   "));
        }

        [Test]
        public void Parse_ThrowsWhenNoTranslationTagAndNoRequestedSource()
        {
            Assert.Throws<FormatException>(() => Parse(
                "SOURCE=only the source is here.\nDISTRACTORS=uno, dos, tres",
                "",
                "Medium",
                "Corporate"));
        }

        [Test]
        public void Parse_RejectsAReplacedSource()
        {
            // Seen live: asked for the card text, the model answered with an invented military
            // sentence, and the tiles matched a sentence the player never saw.
            string raw =
                "SOURCE=Deploy unit Alpha to sector three.\n" +
                "TRANSLATION=Despliegue la unidad Alfa al sector tres.\n" +
                "DISTRACTORS=uno, dos";

            Assert.Throws<System.FormatException>(() => Parse(raw, "Two glasses, one unfinished appointment.", "Medium", "Street"));
        }

        [Test]
        public void Parse_AcceptsAnEchoOfTheRequestedSource()
        {
            string raw =
                "SOURCE=two glasses,  one unfinished appointment.\n" +
                "TRANSLATION=Dos copas, una cita inconclusa.\n" +
                "DISTRACTORS=uno, dos";

            TranslationPuzzle puzzle = Parse(raw, "Two glasses, one unfinished appointment.", "Medium", "Street");
            Assert.AreEqual("Two glasses, one unfinished appointment.", puzzle.source_text);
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

            TranslationPuzzle puzzle = Parse(raw, "", "Medium", "Corporate");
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

            TranslationPuzzle puzzle = Parse(raw, "", "Medium", "Street");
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

            TranslationPuzzle puzzle = Parse(raw, "", "Medium", "Corporate");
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

            TranslationPuzzle puzzle = Parse(raw, "", "Medium", "Street");
            Assert.AreEqual("quoted source", GetStringField(puzzle, "source_text"));
            Assert.AreEqual("traduccion", GetStringArrayField(puzzle, "correct_words")[0]);
        }

        [Test]
        public void Parse_UsesFallbackSourceWhenAbsent()
        {
            // When SOURCE is missing AND requestedSource is empty, the
            // parser uses "Intercepted text" so the UI always has a title.
            string raw = "TRANSLATION=solo la traduccion.";
            TranslationPuzzle puzzle = Parse(raw, "", "Easy", "Street");
            Assert.AreEqual("Intercepted text", GetStringField(puzzle, "source_text"));
        }

        [Test]
        public void Parse_KeepsCategoryAndDifficultyAsLowercase()
        {
            string raw =
                "SOURCE=A short line.\n" +
                "TRANSLATION=Una linea corta.\n" +
                "DISTRACTORS=uno, dos";

            TranslationPuzzle puzzle = Parse(raw, "", "Hard", "Medical");
            Assert.AreEqual("hard", GetStringField(puzzle, "difficulty"));
            Assert.AreEqual("medical", GetStringField(puzzle, "topic_tag"));
        }

        private static TranslationPuzzle Parse(string raw, string source, string difficultyName, string topicName) =>
            TranslationPuzzleTextParser.Parse(raw, source,
                Enum.Parse<TranslationDifficulty>(difficultyName), Enum.Parse<TranslationTopicTag>(topicName));

        private static string GetStringField(TranslationPuzzle target, string fieldName) => fieldName switch
        {
            "source_text" => target.source_text,
            "difficulty" => target.difficulty,
            "topic_tag" => target.topic_tag,
            _ => throw new ArgumentException(fieldName)
        };

        private static string[] GetStringArrayField(TranslationPuzzle target, string fieldName) => fieldName switch
        {
            "correct_words" => target.correct_words,
            "distractor_words" => target.distractor_words,
            _ => throw new ArgumentException(fieldName)
        };
    }
}
