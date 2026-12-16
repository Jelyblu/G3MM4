using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    public class TranslationDirectionPromptTests
    {
        [Test]
        public void BuildFromSpanish_KeepsSourceAndAsksForEnglish()
        {
            string prompt = Build("BuildFromSpanish", "¿Dónde estabas anoche?");
            StringAssert.Contains("Spanish: ¿Dónde estabas anoche?", prompt);
            StringAssert.Contains("TRANSLATION=<the English translation", prompt);
            StringAssert.Contains("English distractor words", prompt);
            StringAssert.DoesNotContain("SOURCE=", prompt);
        }

        [Test]
        public void BuildFromSource_StillAsksForSpanish()
        {
            string prompt = Build("BuildFromSource", "Where were you last night?");
            StringAssert.Contains("TRANSLATION=<Spanish translation only>", prompt);
        }

        private static string Build(string method, string source) => method == "BuildFromSpanish"
            ? TranslationPromptBuilder.BuildFromSpanish(source, TranslationTopicTag.Street, TranslationDifficulty.Easy, 1, "", "", null)
            : TranslationPromptBuilder.BuildFromSource(source, TranslationTopicTag.Street, TranslationDifficulty.Easy, 1, "", "", null);
    }
}
