using G3MM4.Speech;
using NUnit.Framework;

namespace G3MM4.Tests.Speech
{
    public class EnglishVoicePickerTests
    {
        private static SpeechVoice V(string id, string lang) => new(id, id, lang);

        [Test]
        public void Pick_PrefersTheRequestedLocale()
        {
            var voices = new[] { V("es", "es_ES"), V("gb", "en_GB"), V("us", "en_US") };
            Assert.AreEqual("us", EnglishVoicePicker.Pick(voices, "en-US"));
            Assert.AreEqual("gb", EnglishVoicePicker.Pick(voices, "en_GB"));
        }

        [Test]
        public void Pick_FallsBackToTheOtherMainLocaleThenAnyEnglish()
        {
            Assert.AreEqual("gb", EnglishVoicePicker.Pick(new[] { V("au", "en_AU"), V("gb", "en-GB") }, "en-US"));
            Assert.AreEqual("au", EnglishVoicePicker.Pick(new[] { V("es", "es_MX"), V("au", "en_AU") }, "en-US"));
            Assert.AreEqual("en", EnglishVoicePicker.Pick(new[] { V("en", "en") }, "en-US"));
        }

        [Test]
        public void Pick_KeepsTheFirstOfEqualVoices()
        {
            Assert.AreEqual("a", EnglishVoicePicker.Pick(new[] { V("a", "en_US"), V("b", "en_US") }));
        }

        [Test]
        public void Pick_NoEnglishVoiceIsNoVoice()
        {
            Assert.IsNull(EnglishVoicePicker.Pick(new[] { V("es", "es_ES"), V("x", "eng") }));
            Assert.IsNull(EnglishVoicePicker.Pick(new SpeechVoice[0]));
            Assert.IsNull(EnglishVoicePicker.Pick(null));
        }

        [Test]
        public void Pick_SkipsVoicesWithoutId()
        {
            Assert.AreEqual("gb", EnglishVoicePicker.Pick(new[] { V("", "en_US"), V("gb", "en_GB") }));
        }

        [Test]
        public void Pick_EmptyPreferenceMeansEnUs()
        {
            Assert.AreEqual("us", EnglishVoicePicker.Pick(new[] { V("gb", "en_GB"), V("us", "en_US") }, " "));
        }
    }
}
