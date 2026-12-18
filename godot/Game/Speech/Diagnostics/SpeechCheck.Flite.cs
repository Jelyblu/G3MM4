using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Speech.Data;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech.Diagnostics
{
    // The Flite half: real synthesis through libg3mm4_flite (no sound is checked, only the PCM and
    // where it goes): each speaker's line is non-empty audio, the «Escuchar» tap plays it on the
    // speaker's bus, the buses carry their effects, and a missing library falls back to the OS voices.
    // --pcm-dir=/abs writes each speaker's raw Flite PCM as a WAV (before the bus effects).
    // Without the library (a checkout that did not run Tools/Flite/build_flite.sh, Windows) the Flite
    // half is skipped and only the fallback is checked; --require-flite makes the library mandatory.
    public partial class SpeechCheck
    {
        private async Task CheckFlite()
        {
            var flite = FliteSynthesizer.Shared;
            if (flite == null)
            {
                bool required = OS.GetCmdlineUserArgs().Contains("--require-flite");
                if (required) Check(false, "libg3mm4_flite loads (--require-flite; run Tools/Flite/build_flite.sh)");
                else GD.Print($"{Tag} SKIP: no libg3mm4_flite on this platform or checkout; only the OS-voice fallback is checked");
                CheckFallback(null);
                return;
            }
            Check(FliteSynthesizer.BuiltInVoices.All(v => flite.GetVoices().Any(f => f.Id == v)), "every built-in Flite voice registered");
            await DumpPcm(flite, "g3mm4", G3mm4Voice, PlayerLine);
            await DumpPcm(flite, "aegis7", Npc.Voice, NpcLine);

            _speech.UseSynthesizerForDiagnostics(flite);
            Check(_speech.ActiveEngine == SpeechEngineKind.Synthesizer && _speech.IsAvailable, "with the library the service speaks with Flite");
            await Seconds(0.2);
            await TapAndWait(NpcBubble.Label, "VoiceAegis7", "Aegis-7's line plays on his bus");
            await TapAndWait(PlayerBubble.Label, "VoiceG3MM4", "G3MM4's line plays on hers");
            CheckBuses();

            var button = SpeakOn(PlayerBubble.Label);
            Tap(button);
            Check(!_speech.IsSpeaking && !_speech.VoicePlayer.Playing && button.Caption.Text == button.ListenText, "a second tap stops the Flite line");
            await TapAndWait(PlayerBubble.Label, "VoiceG3MM4", "G3MM4's line again");
            for (int i = 0; i < 50 && _speech.IsSpeaking; i++) await Seconds(0.1);
            Check(!_speech.IsSpeaking && button.Caption.Text == button.ListenText, "the end of the clip resets the button");

            CheckFallback(flite);
        }

        private void CheckFallback(FliteSynthesizer restore)
        {
            _speech.UseSynthesizerForDiagnostics(FliteSynthesizer.Load(new[] { "/nonexistent/" + FliteSynthesizer.LibraryFile }));
            Check(_speech.ActiveEngine == SpeechEngineKind.OsVoices, "without the library the OS voices speak");
            _speech.UseSynthesizerForDiagnostics(restore);
        }

        private async Task TapAndWait(Control label, string bus, string what)
        {
            var button = SpeakOn(label);
            if (!Check(button != null, $"{what}: the line has «Escuchar»")) return;
            Hover(label);
            Tap(button);
            await _speech.Synthesis;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(_speech.IsSpeaking && _speech.LastBus == bus && _speech.VoicePlayer.Bus == bus && _speech.VoicePlayer.Playing,
                $"{what} ({_speech.LastBus})");
        }

        private void CheckBuses()
        {
            var chorus = Effect<AudioEffectChorus>("VoiceG3MM4", 0);
            Check(chorus != null && chorus.VoiceCount == 2 && Mathf.IsEqualApprox(chorus.Dry, 0.54f)
                && Mathf.IsEqualApprox(chorus.GetVoiceDelayMs(0), 25f) && Mathf.IsEqualApprox(chorus.GetVoiceDelayMs(1), 40f)
                && Mathf.IsEqualApprox(chorus.GetVoiceRateHz(0), 0.25f) && Mathf.IsEqualApprox(chorus.GetVoiceDepthMs(1), 1.3f),
                "VoiceG3MM4: a two-voice chorus (25/40 ms, 0.25/0.4 Hz, 2/1.3 ms)");
            Check(Effect<AudioEffectAmplify>("VoiceG3MM4", 1) is { VolumeDb: > 2f and < 2.5f }, "…then +2.3 dB (volume=1.3)");
            var delay = Effect<AudioEffectDelay>("VoiceAegis7", 0);
            Check(delay != null && delay.Tap1Active && Mathf.IsEqualApprox(delay.Tap1DelayMs, 40f) && delay.Tap2Active
                && Mathf.IsEqualApprox(delay.Tap2DelayMs, 90f) && delay.FeedbackActive && Mathf.IsEqualApprox(delay.FeedbackDelayMs, 160f),
                "VoiceAegis7: echoes at 40, 90 and 160 ms");
            Check(Effect<AudioEffectLowPassFilter>("VoiceAegis7", 1) is { CutoffHz: 5000f }, "…a 5 kHz low-pass");
            Check(Effect<AudioEffectAmplify>("VoiceAegis7", 2) is { VolumeDb: > 2f and < 2.5f }, "…then +2.3 dB");
            Check(AudioServer.GetBusSend(AudioServer.GetBusIndex("VoiceG3MM4")) == "Voice"
                && AudioServer.GetBusSend(AudioServer.GetBusIndex("VoiceAegis7")) == "Voice", "both buses feed the Voice bus");
            Check(Effect<AudioEffectHardLimiter>("Voice", 0) != null, "…whose limiter keeps the makeup gain from clipping");
        }

        private static T Effect<T>(string bus, int index) where T : AudioEffect
        {
            int i = AudioServer.GetBusIndex(bus);
            return i >= 0 && index < AudioServer.GetBusEffectCount(i) ? AudioServer.GetBusEffect(i, index) as T : null;
        }

        private async Task DumpPcm(FliteSynthesizer flite, string name, VoiceProfile voice, string line)
        {
            var synth = voice.ToStyle().Synth;
            var clip = await Task.Run(() => flite.Synthesize(line, synth.Voice, synth.PitchHz, synth.DurationStretch));
            if (!Check(clip != null && clip.Seconds > 0.5, $"Flite speaks {name}'s line ({synth.Voice}, {clip?.Seconds:0.00} s)")) return;
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--pcm-dir="))?.Substring(10);
            if (dir == null) return;
            string path = Path.Combine(dir, $"flite_{name}.wav");
            WriteWav(path, clip);
            GD.Print($"{Tag} wrote {path} ({clip.Seconds:0.00} s, {clip.SampleRate} Hz)");
        }

        private static void WriteWav(string path, PcmClip clip)
        {
            byte[] data = clip.ToLittleEndianBytes();
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF"u8); w.Write(36 + data.Length); w.Write("WAVEfmt "u8);
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(clip.SampleRate); w.Write(clip.SampleRate * 2);
            w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(data.Length); w.Write(data);
        }
    }
}
