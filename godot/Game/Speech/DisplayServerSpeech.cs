using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// The OS voices through Godot's DisplayServer TTS (Android TextToSpeech, SAPI, AVSpeech,
    /// speech-dispatcher). Needs <c>audio/general/text_to_speech</c> on in project.godot.
    /// </summary>
    public sealed class DisplayServerSpeech : ITextToSpeech, IDisposable
    {
        public event Action<int> UtteranceEnded;

        public SpeechEngineKind Kind => SpeechEngineKind.OsVoices;

        private readonly Callable _onEnded;

        public DisplayServerSpeech()
        {
            _onEnded = Callable.From<int>(OnEnded);
            if (!IsSupported) return;
            DisplayServer.TtsSetUtteranceCallback(DisplayServer.TtsUtteranceEvent.Ended, _onEnded);
            DisplayServer.TtsSetUtteranceCallback(DisplayServer.TtsUtteranceEvent.Canceled, _onEnded);
        }

        public static bool IsSupported =>
            DisplayServer.HasFeature(DisplayServer.Feature.TextToSpeech) && (OS.GetName() != "Linux" || LinuxDispatcherFound.Value);

        // Without the speech-dispatcher daemon (a running socket, or the program to autospawn) Godot
        // keeps no synth and every TTS call logs `Parameter "synth" is null`. Arch ships the client
        // library apart from the daemon, so the library alone proves nothing.
        private static readonly Lazy<bool> LinuxDispatcherFound = new(() =>
            OnPath("speech-dispatcher")
            || File.Exists(Path.Combine(System.Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? "/nonexistent",
                "speech-dispatcher", "speechd.sock")));

        private static bool OnPath(string program) =>
            (System.Environment.GetEnvironmentVariable("PATH") ?? "/usr/bin:/usr/local/bin")
                .Split(':', StringSplitOptions.RemoveEmptyEntries)
                .Any(dir => File.Exists(Path.Combine(dir, program)));

        public IReadOnlyList<SpeechVoice> GetVoices()
        {
            var list = new List<SpeechVoice>();
            if (!IsSupported) return list;
            // Disposed here: an undisposed result is released by a finalizer that can run after engine shutdown.
            var voices = DisplayServer.TtsGetVoices();
            using var native = (Godot.Collections.Array)voices;
            foreach (var voice in voices)
            {
                using (voice)
                    list.Add(new SpeechVoice(Read(voice, "id"), Read(voice, "name"), Read(voice, "language")));
            }
            return list;
        }

        // interrupt: true is the platform's own "a new request stops the current one".
        public void Speak(SpeechRequest r)
        {
            if (IsSupported) DisplayServer.TtsSpeak(r.Text, r.VoiceId, r.Volume, r.Pitch, r.Rate, r.UtteranceId, true);
        }

        public void Stop()
        {
            if (IsSupported) DisplayServer.TtsStop();
        }

        public void Dispose()
        {
            if (!IsSupported) return;
            DisplayServer.TtsSetUtteranceCallback(DisplayServer.TtsUtteranceEvent.Ended, default);
            DisplayServer.TtsSetUtteranceCallback(DisplayServer.TtsUtteranceEvent.Canceled, default);
        }

        private static string Read(Godot.Collections.Dictionary voice, string key) =>
            voice.TryGetValue(key, out var value) ? value.AsString() : "";

        // The platform's speech thread raises these; Godot posts them deferred, and deferring again
        // keeps them on the main thread even on a platform that does not.
        private void OnEnded(int id) => Callable.From(() => UtteranceEnded?.Invoke(id)).CallDeferred();
    }
}
