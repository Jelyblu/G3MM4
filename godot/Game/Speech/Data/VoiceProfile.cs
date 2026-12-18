using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech.Data
{
    /// <summary>
    /// How one speaker sounds when its English lines are read aloud (G3MM4, each NPC). Voice ids
    /// differ per device, so <see cref="PreferredVoiceIds"/> is a wish list: when none is there the
    /// device's usual English voice speaks, and <see cref="Pitch"/> and <see cref="RateScale"/>
    /// still set the speaker apart.
    /// </summary>
    [GlobalClass]
    public partial class VoiceProfile : Resource
    {
        /// <summary>Platform voice ids, best first (e.g. Android "en-us-x-tpd-local"); missing ones are skipped.</summary>
        [Export] public string[] PreferredVoiceIds { get; set; } = System.Array.Empty<string>();

        /// <summary>1 is the voice's own pitch.</summary>
        [Export(PropertyHint.Range, "0.5,2,0.05")] public float Pitch { get; set; } = 1f;

        /// <summary>Multiplies the SpeechService rate; 1 keeps it.</summary>
        [Export(PropertyHint.Range, "0.5,2,0.05")] public float RateScale { get; set; } = 1f;

        public SpeechVoiceStyle ToStyle() => new(PreferredVoiceIds, Pitch, RateScale);

        /// <summary>The style of <paramref name="voice"/>; null is the default voice.</summary>
        public static SpeechVoiceStyle StyleOf(VoiceProfile voice) =>
            voice != null ? voice.ToStyle() : SpeechVoiceStyle.Default;
    }
}
