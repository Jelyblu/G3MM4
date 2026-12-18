using G3MM4.Game.Speech.Data;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    // Which engine speaks (speech.md, «Motor»): Flite, synthesized in the game and played on each
    // speaker's audio bus, where libg3mm4_flite loads (Linux x86_64, Android arm64); the OS voices
    // everywhere else, so «Escuchar» still works without the library.
    public partial class SpeechService
    {
        /// <summary>Off speaks with the OS voices even where Flite is there.</summary>
        [Export] public bool UseFlite { get; set; } = true;

        /// <summary>Plays Flite's lines; its bus is switched to each speaker's.</summary>
        [Export] public AudioStreamPlayer VoicePlayer { get; set; }

        /// <summary>How a line with no speaker sounds (signs, the decoder's signal).</summary>
        [Export] public VoiceProfile DefaultVoice { get; set; }

        /// <summary>The bus of a speaker that names none, or names one the layout lacks.</summary>
        [Export] public string DefaultBus { get; set; } = "Voice";

        private AudioPlayerOutput _output;

        /// <summary>The engine speaking now; null before _Ready.</summary>
        public SpeechEngineKind? ActiveEngine => _tts?.Kind;

        /// <summary>Diagnostics: the bus the last synthesized line played on.</summary>
        public string LastBus => _output?.LastBus ?? "";

        /// <summary>Diagnostics: the last synthesis, done when its audio reached the player.</summary>
        public System.Threading.Tasks.Task Synthesis =>
            (_tts as SynthesizedSpeech)?.Synthesis ?? System.Threading.Tasks.Task.CompletedTask;

        /// <summary>Diagnostics only: choose the engine as _Ready does, with <paramref name="synth"/> as Flite (null: none).</summary>
        public void UseSynthesizerForDiagnostics(ISpeechSynthesizer synth) => UseEngine(synth);

        // The synthesis finishes on a worker thread; its audio is played on the main thread. Once the
        // autoload is gone (quitting) nothing is queued on an engine shutting down.
        private static void Post(System.Action action)
        {
            if (s_active != null && IsInstanceValid(s_active)) Callable.From(action).CallDeferred();
        }
    }
}
