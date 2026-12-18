using G3MM4.Speech;
using NUnit.Framework;

namespace G3MM4.Tests.Speech
{
    public class VoiceStylePickerTests
    {
        private static readonly SpeechVoice[] Voices =
        {
            new("es-es-x-eee-local", "Spanish", "es_ES"),
            new("en-us-x-sfg-network", "US online", "en_US"),
            new("en-us-x-tpd-local", "US male", "en_US"),
            new("en-us-x-iol-local", "US other", "en_US"),
            new("en-gb-x-rjs-local", "GB", "en_GB"),
        };

        [Test]
        public void Pick_TakesTheFirstPreferredIdTheDeviceHas()
        {
            var style = new SpeechVoiceStyle(new[] { "missing", "en-gb-x-rjs-local", "en-us-x-tpd-local" });
            Assert.AreEqual("en-gb-x-rjs-local", VoiceStylePicker.Pick(Voices, style));
        }

        [Test]
        public void Pick_MatchesIdsIgnoringCase()
        {
            var style = new SpeechVoiceStyle(new[] { "EN-US-X-TPD-LOCAL" });
            Assert.AreEqual("en-us-x-tpd-local", VoiceStylePicker.Pick(Voices, style));
        }

        [Test]
        public void Pick_NoPreferredIdAvailable_FallsBackToTheLocalEnglishVoice()
        {
            var style = new SpeechVoiceStyle(new[] { "not-on-this-phone" }, 1.2f);
            Assert.AreEqual(EnglishVoicePicker.Pick(Voices), VoiceStylePicker.Pick(Voices, style));
            Assert.AreEqual("en-us-x-iol-local", VoiceStylePicker.Pick(Voices, style));
        }

        [Test]
        public void Pick_IgnoresAPreferredVoiceThatIsNotEnglish()
        {
            var style = new SpeechVoiceStyle(new[] { "es-es-x-eee-local" });
            Assert.AreEqual("en-us-x-iol-local", VoiceStylePicker.Pick(Voices, style));
        }

        [Test]
        public void Pick_NullStyleOrNoEnglishVoice()
        {
            Assert.AreEqual("en-us-x-iol-local", VoiceStylePicker.Pick(Voices, null));
            Assert.IsNull(VoiceStylePicker.Pick(new[] { Voices[0] }, new SpeechVoiceStyle(new[] { "es-es-x-eee-local" })));
            Assert.IsNull(VoiceStylePicker.Pick(null, SpeechVoiceStyle.Default));
        }

        [Test]
        public void Style_ClampsPitchAndRejectsABadRate()
        {
            var style = new SpeechVoiceStyle(new[] { " a ", "", null }, 3f, -1f);
            Assert.AreEqual(2f, style.Pitch);
            Assert.AreEqual(1f, style.RateScale);
            Assert.AreEqual(1, style.PreferredVoiceIds.Count);
            Assert.AreEqual("a", style.PreferredVoiceIds[0]);
            Assert.AreEqual(SpeechVoiceStyle.MinPitch, new SpeechVoiceStyle(null, -1f).Pitch);
            Assert.AreEqual(1f, new SpeechVoiceStyle(null, float.NaN).Pitch);
        }
    }
}
