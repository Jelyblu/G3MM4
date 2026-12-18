using System;

namespace G3MM4.Speech
{
    /// <summary>
    /// How one speaker sounds with a voice the game synthesizes itself (Flite): which built-in
    /// voice, its pitch in Hz, how stretched its durations are and the audio bus its sound goes
    /// through (where the speaker's effects live). The OS voices ignore all of this.
    /// </summary>
    public sealed class SynthVoiceSettings
    {
        public const float MinPitchHz = 40f;
        public const float MaxPitchHz = 400f;
        public const float MinStretch = 0.25f;
        public const float MaxStretch = 4f;

        public static readonly SynthVoiceSettings Default = new();

        public SynthVoiceSettings(string voice = "", float pitchHz = 0f, float durationStretch = 1f, string bus = "")
        {
            Voice = voice?.Trim() ?? "";
            PitchHz = float.IsFinite(pitchHz) && pitchHz > 0f ? Math.Clamp(pitchHz, MinPitchHz, MaxPitchHz) : 0f;
            DurationStretch = float.IsFinite(durationStretch) && durationStretch > 0f
                ? Math.Clamp(durationStretch, MinStretch, MaxStretch)
                : 1f;
            Bus = bus?.Trim() ?? "";
        }

        /// <summary>The synthesizer's voice name (Flite: "slt", "rms"…); empty is the synthesizer's default.</summary>
        public string Voice { get; }

        /// <summary>Mean pitch in Hz (Flite's int_f0_target_mean); 0 keeps the voice's own.</summary>
        public float PitchHz { get; }

        /// <summary>Above 1 is slower (Flite's duration_stretch).</summary>
        public float DurationStretch { get; }

        /// <summary>The audio bus the voice plays on; empty is the service's default bus.</summary>
        public string Bus { get; }
    }
}
