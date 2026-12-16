using System;
using NUnit.Framework;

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

        private static string Build(string method, string source)
        {
            Type ui = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.UI.TranslationGameUI");
            object topic = Enum.Parse(ui.GetNestedType("TopicTag"), "Street");
            object difficulty = Enum.Parse(ui.GetNestedType("Difficulty"), "Easy");
            var m = TestTypeLookup.Find("G3MM4.Gameplay.Translation.Runtime.TranslationPromptBuilder").GetMethod(method);
            return (string)m.Invoke(null, new object[] { source, topic, difficulty, 1, "", "", null });
        }
    }
}
