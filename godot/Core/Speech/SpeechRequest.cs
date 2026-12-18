namespace G3MM4.Speech
{
    /// <summary>One line to say, already resolved for the engine that says it.</summary>
    public readonly struct SpeechRequest
    {
        public SpeechRequest(string text, string voiceId, int volume, float pitch, float rate, int utteranceId,
            SynthVoiceSettings synth = null, float synthStretch = 1f)
        {
            Text = text ?? "";
            VoiceId = voiceId;
            Volume = volume;
            Pitch = pitch;
            Rate = rate;
            UtteranceId = utteranceId;
            _synth = synth;
            SynthStretch = synthStretch;
        }

        public string Text { get; }
        public string VoiceId { get; }

        /// <summary>0–100.</summary>
        public int Volume { get; }

        /// <summary>OS voices: 0.5–2, 1 is the voice's own pitch.</summary>
        public float Pitch { get; }

        /// <summary>OS voices: 1 is the platform's normal speed.</summary>
        public float Rate { get; }

        public int UtteranceId { get; }

        private readonly SynthVoiceSettings _synth;

        /// <summary>Synthesizer: the speaker's pitch and bus (the defaults on a default(SpeechRequest)).</summary>
        public SynthVoiceSettings Synth => _synth ?? SynthVoiceSettings.Default;

        /// <summary>Synthesizer: the final duration stretch, the speaker's times the service's rate.</summary>
        public float SynthStretch { get; }
    }
}
