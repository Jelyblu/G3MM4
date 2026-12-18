using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech.Data
{
    /// <summary>
    /// How one speaker sounds when its English lines are read aloud (G3MM4, each NPC). The game
    /// speaks with Flite where its library is there (Linux, Android) and the Flite group applies:
    /// a built-in voice, its pitch, its pace and the audio bus whose effects make the speaker's
    /// sound. Elsewhere the OS voices speak: voice ids differ per device, so
    /// <see cref="PreferredVoiceIds"/> is a wish list, and <see cref="Pitch"/> and
    /// <see cref="RateScale"/> still set the speaker apart.
    /// </summary>
    [GlobalClass]
    public partial class VoiceProfile : Resource
    {
        /// <summary>Platform voice ids, best first (e.g. Android "en-us-x-tpd-local"); missing ones are skipped.</summary>
        [ExportGroup("OS voice (fallback)")]
        [Export] public string[] PreferredVoiceIds { get; set; } = System.Array.Empty<string>();

        /// <summary>1 is the voice's own pitch.</summary>
        [Export(PropertyHint.Range, "0.5,2,0.05")] public float Pitch { get; set; } = 1f;

        /// <summary>Multiplies the SpeechService rate; 1 keeps it.</summary>
        [Export(PropertyHint.Range, "0.5,2,0.05")] public float RateScale { get; set; } = 1f;

        /// <summary>One of the voices built into libg3mm4_flite (FliteSynthesizer.BuiltInVoices); empty is any.</summary>
        [ExportGroup("Flite")]
        [Export(PropertyHint.Enum, "slt,rms,awb,kal16")] public string FliteVoice { get; set; } = "slt";

        /// <summary>Mean pitch in Hz (flite --setf int_f0_target_mean); 0 keeps the voice's own.</summary>
        [Export(PropertyHint.Range, "0,400,1")] public float FlitePitchHz { get; set; }

        /// <summary>Above 1 is slower (flite --setf duration_stretch), at the SpeechService's default rate.</summary>
        [Export(PropertyHint.Range, "0.5,2,0.01")] public float FliteDurationStretch { get; set; } = 1f;

        /// <summary>The audio bus (default_bus_layout.tres) whose effects shape this speaker; empty is SpeechService.DefaultBus.</summary>
        [Export] public string Bus { get; set; } = "";

        public SpeechVoiceStyle ToStyle() =>
            new(PreferredVoiceIds, Pitch, RateScale, new SynthVoiceSettings(FliteVoice, FlitePitchHz, FliteDurationStretch, Bus));

        /// <summary>The style of <paramref name="voice"/>; null is the default voice.</summary>
        public static SpeechVoiceStyle StyleOf(VoiceProfile voice) =>
            voice != null ? voice.ToStyle() : SpeechVoiceStyle.Default;
    }
}
