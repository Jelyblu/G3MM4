using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// How one speaker sounds. With the OS voices: the voices to try first (ids differ per device,
    /// so any may be missing), a pitch and a rate multiplier, which still tell speakers apart on a
    /// device with a single English voice. With the synthesizer: <see cref="Synth"/>.
    /// </summary>
    public sealed class SpeechVoiceStyle
    {
        // Android's setPitch rejects 0 and below; a floor of 0.5 is still very deep.
        public const float MinPitch = 0.5f;
        public const float MaxPitch = 2f;

        /// <summary>The platform's voice, pitch 1, the service's rate: how every line sounded before speakers had voices.</summary>
        public static readonly SpeechVoiceStyle Default = new();

        public SpeechVoiceStyle(IEnumerable<string> preferredVoiceIds = null, float pitch = 1f, float rateScale = 1f,
            SynthVoiceSettings synth = null)
        {
            Synth = synth ?? SynthVoiceSettings.Default;
            var ids = new List<string>();
            if (preferredVoiceIds != null)
                foreach (string id in preferredVoiceIds)
                    if (!string.IsNullOrWhiteSpace(id)) ids.Add(id.Trim());
            PreferredVoiceIds = ids;
            Pitch = float.IsFinite(pitch) ? Math.Clamp(pitch, MinPitch, MaxPitch) : 1f;
            RateScale = float.IsFinite(rateScale) && rateScale > 0f ? rateScale : 1f;
        }

        /// <summary>In order of preference; empty means the platform's best English voice.</summary>
        public IReadOnlyList<string> PreferredVoiceIds { get; }

        /// <summary>0.5–2, 1 is the voice's own pitch.</summary>
        public float Pitch { get; }

        /// <summary>Multiplies the service's rate; 1 keeps it.</summary>
        public float RateScale { get; }

        /// <summary>The speaker's synthesized voice, pitch, stretch and bus.</summary>
        public SynthVoiceSettings Synth { get; }

        /// <summary>The voices to try first on <paramref name="kind"/>: the OS ids, or the one synthesizer voice.</summary>
        public IReadOnlyList<string> VoiceIdsFor(SpeechEngineKind kind) =>
            kind == SpeechEngineKind.Synthesizer
                ? (Synth.Voice.Length > 0 ? new[] { Synth.Voice } : Array.Empty<string>())
                : PreferredVoiceIds;
    }
}
