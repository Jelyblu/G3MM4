using System;
using System.Collections.Generic;
using G3MM4.Speech;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Speech
{
    public class SynthesizedSpeechTests
    {
        private FakeSynthesizer _synth;
        private FakePcmOutput _output;
        private Queue<Action> _main;
        private SynthesizedSpeech _speech;
        private List<int> _ended;

        [SetUp]
        public void SetUp()
        {
            _synth = new FakeSynthesizer();
            _synth.Voices.Add(new SpeechVoice("slt", "Flite slt", "en_US"));
            _output = new FakePcmOutput();
            _main = new Queue<Action>();
            _speech = new SynthesizedSpeech(_synth, _output, a => { lock (_main) _main.Enqueue(a); }, "Voice");
            _ended = new List<int>();
            _speech.UtteranceEnded += _ended.Add;
        }

        private void RunMain()
        {
            _speech.Synthesis.Wait();
            lock (_main) while (_main.Count > 0) _main.Dequeue()();
        }

        private static SpeechRequest Line(string text, int id, string bus = "") =>
            new(text, "slt", 80, 1f, 0.9f, id, new SynthVoiceSettings("slt", 200f, 0.95f, bus), 1.1f);

        [Test]
        public void Speak_SynthesizesOffTheCallAndPlaysOnTheSpeakersBus()
        {
            _speech.Speak(Line("Hello", 1, "VoiceG3MM4"));
            Assert.AreEqual(0, _output.Played.Count, "nothing plays before the main thread gets the audio");
            RunMain();
            Assert.AreEqual(("Hello", "slt", 200f, 1.1f), _synth.Calls[0]);
            Assert.AreEqual("VoiceG3MM4", _output.Played[0].Bus);
            Assert.AreEqual(80, _output.Played[0].Volume);
            Assert.AreEqual(5, _output.Played[0].Clip.Samples.Length);
        }

        [Test]
        public void Speak_ASpeakerWithoutBus_UsesTheDefaultBus()
        {
            _speech.Speak(Line("Hello", 1));
            RunMain();
            Assert.AreEqual("Voice", _output.Played[0].Bus);
        }

        [Test]
        public void EndOfTheClip_EndsTheUtterance()
        {
            _speech.Speak(Line("Hello", 1));
            RunMain();
            _output.Finish();
            CollectionAssert.AreEqual(new[] { 1 }, _ended);
        }

        [Test]
        public void ALineReplacedWhileSynthesizing_EndsAtOnceAndIsNeverPlayed()
        {
            _speech.Speak(Line("First", 1));
            var first = _speech.Synthesis;
            _speech.Speak(Line("Second", 2));
            CollectionAssert.AreEqual(new[] { 1 }, _ended);
            first.Wait();
            RunMain();
            Assert.AreEqual(1, _output.Played.Count);
            Assert.AreEqual(2, _output.Played[0].Id);
        }

        [Test]
        public void StopWhileSynthesizing_PlaysNothing()
        {
            _speech.Speak(Line("Hello", 1));
            _speech.Stop();
            RunMain();
            Assert.AreEqual(0, _output.Played.Count);
            CollectionAssert.AreEqual(new[] { 1 }, _ended);
        }

        [Test]
        public void Stop_WhilePlaying_StopsTheOutputAndEndsOnce()
        {
            _speech.Speak(Line("Hello", 1));
            RunMain();
            _speech.Stop();
            _output.Finish();
            Assert.AreEqual(1, _output.StopCount);
            CollectionAssert.AreEqual(new[] { 1 }, _ended);
        }

        [Test]
        public void NoAudio_EndsTheUtterance()
        {
            _synth.Silent = true;
            _speech.Speak(Line("Hello", 1));
            RunMain();
            Assert.AreEqual(0, _output.Played.Count);
            CollectionAssert.AreEqual(new[] { 1 }, _ended);
        }

        [Test]
        public void AfterDispose_LateAudioIsDropped()
        {
            _speech.Speak(Line("Hello", 1));
            _speech.Dispose();
            RunMain();
            Assert.AreEqual(0, _output.Played.Count);
        }

        [Test]
        public void PcmClip_IsLittleEndian16Bit()
        {
            var clip = new PcmClip(new short[] { 0x0102, -2 }, 16000);
            CollectionAssert.AreEqual(new byte[] { 0x02, 0x01, 0xFE, 0xFF }, clip.ToLittleEndianBytes());
            Assert.AreEqual(2.0 / 16000, clip.Seconds, 1e-9);
        }

        [Test]
        public void EngineChoice_SynthesizerOnlyWhenWantedAndItHasAnEnglishVoice()
        {
            Assert.AreEqual(SpeechEngineKind.Synthesizer, SpeechEngineChoice.Pick(true, _synth));
            Assert.AreEqual(SpeechEngineKind.OsVoices, SpeechEngineChoice.Pick(false, _synth));
            Assert.AreEqual(SpeechEngineKind.OsVoices, SpeechEngineChoice.Pick(true, null));
            Assert.AreEqual(SpeechEngineKind.OsVoices, SpeechEngineChoice.Pick(true, new FakeSynthesizer()),
                "a library that loaded but registered no voice falls back to the OS voices");
        }

        [Test]
        public void ALineReplacedBeforeItsTurnOnTheWorker_IsNeverSynthesized()
        {
            var worker = new ManualTaskScheduler();
            using var speech = new SynthesizedSpeech(_synth, _output, a => { lock (_main) _main.Enqueue(a); }, "Voice", null, worker);
            speech.Speak(Line("First", 1));
            speech.Speak(Line("Second", 2));
            speech.Stop();
            speech.Speak(Line("Third", 3));
            worker.RunAll();
            speech.Synthesis.Wait();
            lock (_main) while (_main.Count > 0) _main.Dequeue()();
            Assert.AreEqual(1, _synth.Calls.Count);
            Assert.AreEqual("Third", _synth.Calls[0].Text);
            Assert.AreEqual(3, _output.Played[0].Id);
        }

        [Test]
        public void AThrowingSynthesizer_EndsTheLineAndIsReportedOnce()
        {
            var failures = new List<Exception>();
            var throwing = new ThrowingSynthesizer();
            using var speech = new SynthesizedSpeech(throwing, _output, a => { lock (_main) _main.Enqueue(a); }, "Voice", failures.Add);
            var ended = new List<int>();
            speech.UtteranceEnded += ended.Add;
            for (int id = 1; id <= 2; id++)
            {
                speech.Speak(Line("Hello", id));
                try { speech.Synthesis.Wait(); } catch (AggregateException) { }
                lock (_main) while (_main.Count > 0) _main.Dequeue()();
            }
            Assert.AreEqual(1, failures.Count);
            CollectionAssert.AreEqual(new[] { 1, 2 }, ended);
        }

        [Test]
        public void DefaultRequest_HasDefaultSynthSettings()
        {
            Assert.AreSame(SynthVoiceSettings.Default, default(SpeechRequest).Synth);
        }

        private sealed class ThrowingSynthesizer : ISpeechSynthesizer
        {
            public IReadOnlyList<SpeechVoice> GetVoices() => new[] { new SpeechVoice("slt", "slt", "en_US") };
            public PcmClip Synthesize(string text, string voice, float pitchHz, float durationStretch) =>
                throw new InvalidOperationException("native failure");
        }
    }
}
