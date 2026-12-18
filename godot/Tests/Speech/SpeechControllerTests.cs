using G3MM4.Speech;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests.Speech
{
    public class SpeechControllerTests
    {
        private FakeTextToSpeech _tts;
        private SpeechController _speech;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _tts = new FakeTextToSpeech();
            _tts.Voices.Add(new SpeechVoice("es", "Spanish", "es_ES"));
            _tts.Voices.Add(new SpeechVoice("us", "English", "en_US"));
            _speech = new SpeechController(_tts) { Rate = 0.9f, Volume = 70 };
            _speech.Changed += () => _changes++;
            _speech.RefreshVoice();
            _changes = 0;
        }

        [TearDown]
        public void TearDown() => _speech.Dispose();

        [Test]
        public void Speak_SendsCleanedTextWithTheEnglishVoiceAndSettings()
        {
            Assert.IsTrue(_speech.Speak("[b]Hello[/b]   there"));
            var spoken = _tts.Spoken[0];
            Assert.AreEqual("Hello there", spoken.Text);
            Assert.AreEqual("us", spoken.Voice);
            Assert.AreEqual(70, spoken.Volume);
            Assert.AreEqual(0.9f, spoken.Rate);
            Assert.AreEqual(1f, spoken.Pitch);
            Assert.AreEqual("Hello there", _speech.SpeakingText);
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void Toggle_SameTextStopsIt()
        {
            _speech.Toggle("Hello there");
            Assert.IsFalse(_speech.Toggle("Hello   there"));
            Assert.IsFalse(_speech.IsSpeaking);
            Assert.AreEqual(1, _tts.StopCount);
            Assert.AreEqual(1, _tts.Spoken.Count);
        }

        [Test]
        public void Toggle_OtherTextReplacesTheCurrentOne()
        {
            _speech.Toggle("First line");
            Assert.IsTrue(_speech.Toggle("Second line"));
            Assert.AreEqual("Second line", _speech.SpeakingText);
            Assert.AreEqual(2, _tts.Spoken.Count);
            Assert.IsTrue(_speech.IsSpeakingText("Second line"));
            Assert.IsFalse(_speech.IsSpeakingText("First line"));
        }

        [Test]
        public void EndOfTheUtterance_ClearsTheState()
        {
            _speech.Speak("Hello there");
            _tts.Finish();
            Assert.IsFalse(_speech.IsSpeaking);
            Assert.AreEqual(2, _changes);
        }

        [Test]
        public void LateEndOfAReplacedUtterance_IsIgnored()
        {
            _speech.Speak("First line");
            int firstId = _tts.Spoken[0].Id;
            _speech.Speak("Second line");
            _tts.RaiseEnded(firstId);
            Assert.AreEqual("Second line", _speech.SpeakingText);
        }

        [Test]
        public void NoEnglishVoice_IsUnavailableAndSpeaksNothing()
        {
            _tts.Voices.RemoveAt(1);
            _speech.RefreshVoice();
            Assert.IsFalse(_speech.IsAvailable);
            Assert.IsFalse(_speech.Speak("Hello there"));
            Assert.AreEqual(0, _tts.Spoken.Count);
        }

        [Test]
        public void LosingTheVoiceWhileSpeaking_StopsIt()
        {
            _speech.Speak("Hello there");
            _tts.Voices.Clear();
            _speech.RefreshVoice();
            Assert.IsFalse(_speech.IsSpeaking);
            Assert.AreEqual(1, _tts.StopCount);
        }

        [Test]
        public void EmptyText_SpeaksNothing()
        {
            Assert.IsFalse(_speech.Speak("[i] [/i]"));
            Assert.AreEqual(0, _tts.Spoken.Count);
        }

        [Test]
        public void Stop_WhenSilent_DoesNothing()
        {
            _speech.Stop();
            Assert.AreEqual(0, _tts.StopCount);
            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void Speak_WithAStyle_UsesItsVoicePitchAndScaledRate()
        {
            _tts.Voices.Add(new SpeechVoice("gb", "British", "en_GB"));
            _speech.RefreshVoice();
            Assert.IsTrue(_speech.Speak("Halt, detective.", new SpeechVoiceStyle(new[] { "gb" }, 0.75f, 0.8f)));
            var spoken = _tts.Spoken[0];
            Assert.AreEqual("gb", spoken.Voice);
            Assert.AreEqual(0.75f, spoken.Pitch);
            Assert.AreEqual(0.9f * 0.8f, spoken.Rate, 1e-5f);
        }

        [Test]
        public void Speak_StyleWithAMissingVoice_FallsBackToTheDefaultVoiceButKeepsPitch()
        {
            Assert.IsTrue(_speech.Speak("Hello there", new SpeechVoiceStyle(new[] { "absent" }, 1.2f)));
            Assert.AreEqual("us", _tts.Spoken[0].Voice);
            Assert.AreEqual(1.2f, _tts.Spoken[0].Pitch);
        }

        [Test]
        public void Toggle_SameTextInAnotherStyle_StillStops()
        {
            _speech.Toggle("Hello there", new SpeechVoiceStyle(null, 1.2f));
            Assert.IsFalse(_speech.Toggle("Hello there", new SpeechVoiceStyle(null, 0.7f)));
            Assert.IsFalse(_speech.IsSpeaking);
        }

        [Test]
        public void Speak_ALargeRateScale_IsClampedToThePlatformMaximum()
        {
            Assert.IsTrue(_speech.Speak("Hello there", new SpeechVoiceStyle(null, 1f, 50f)));
            Assert.AreEqual(10f, _tts.Spoken[0].Rate);
        }

        [Test]
        public void Synthesizer_UsesTheSpeakersSynthVoicePitchAndBus()
        {
            _tts.Kind = SpeechEngineKind.Synthesizer;
            _tts.Voices.Clear();
            _tts.Voices.Add(new SpeechVoice("rms", "Flite rms", "en_US"));
            _tts.Voices.Add(new SpeechVoice("slt", "Flite slt", "en_US"));
            _speech.RefreshVoice();
            var aegis = new SpeechVoiceStyle(new[] { "en-us-x-tpd-local" }, 0.75f, 0.85f,
                new SynthVoiceSettings("slt", 85f, 1.2f, "VoiceAegis7"));
            Assert.IsTrue(_speech.Speak("Halt.", aegis));
            var r = _tts.Requests[0];
            Assert.AreEqual("slt", r.VoiceId, "the synth voice, not the OS ids");
            Assert.AreEqual(85f, r.Synth.PitchHz);
            Assert.AreEqual("VoiceAegis7", r.Synth.Bus);
            Assert.AreEqual(1.2f, r.SynthStretch, 1e-5f, "at the reference rate the stretch is the speaker's own");
        }

        [Test]
        public void Synthesizer_MissingSynthVoice_FallsBackToTheDefaultEnglishVoice()
        {
            _tts.Kind = SpeechEngineKind.Synthesizer;
            _tts.Voices.Add(new SpeechVoice("awb", "Flite awb", "en_US"));
            _speech.RefreshVoice();
            _speech.Speak("Hello", new SpeechVoiceStyle(synth: new SynthVoiceSettings("absent")));
            Assert.AreEqual(EnglishVoicePicker.Pick(_tts.Voices), _tts.Requests[0].VoiceId);
        }

        [Test]
        public void SynthStretch_ASlowerServiceRateStretchesMore()
        {
            _speech.Rate = 0.45f;
            Assert.AreEqual(2f, _speech.SynthStretch(new SynthVoiceSettings(durationStretch: 1f)), 1e-5f);
            _speech.Rate = 0f;
            Assert.AreEqual(1f, _speech.SynthStretch(null), 1e-5f, "a broken rate keeps the speaker's stretch");
        }

        [Test]
        public void SynthSettings_ClampPitchAndStretch()
        {
            var s = new SynthVoiceSettings(" slt ", 9000f, -1f, null);
            Assert.AreEqual("slt", s.Voice);
            Assert.AreEqual(SynthVoiceSettings.MaxPitchHz, s.PitchHz);
            Assert.AreEqual(1f, s.DurationStretch);
            Assert.AreEqual("", s.Bus);
            Assert.AreEqual(0f, new SynthVoiceSettings(pitchHz: float.NaN).PitchHz);
        }
    }
}
