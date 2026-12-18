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
        public void Pick_EqualVoicesBreakByIdNotListOrder()
        {
            Assert.AreEqual("a", EnglishVoicePicker.Pick(new[] { V("b", "en_US"), V("a", "en_US") }));
            Assert.AreEqual("a", EnglishVoicePicker.Pick(new[] { V("a", "en_US"), V("b", "en_US") }));
        }

        [Test]
        public void Pick_PrefersALocalVoiceWithinTheSameLocale()
        {
            var voices = new[] { V("en-us-x-iob-network", "en_US"), V("en-us-x-sfg-local", "en_US") };
            Assert.AreEqual("en-us-x-sfg-local", EnglishVoicePicker.Pick(voices));
        }

        [Test]
        public void Pick_LocaleStillBeatsLocalVoice()
        {
            var voices = new[] { V("en-gb-x-local", "en_GB"), V("en-us-x-network", "en_US") };
            Assert.AreEqual("en-us-x-network", EnglishVoicePicker.Pick(voices, "en-US"));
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
