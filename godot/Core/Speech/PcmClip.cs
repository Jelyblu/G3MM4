using System;

namespace G3MM4.Speech
{
    /// <summary>Synthesized speech: 16-bit mono samples at <see cref="SampleRate"/>.</summary>
    public sealed class PcmClip
    {
        public PcmClip(short[] samples, int sampleRate)
        {
            Samples = samples ?? Array.Empty<short>();
            SampleRate = sampleRate;
        }

        public short[] Samples { get; }
        public int SampleRate { get; }
        public bool IsEmpty => Samples.Length == 0 || SampleRate <= 0;
        public double Seconds => SampleRate > 0 ? (double)Samples.Length / SampleRate : 0;

        /// <summary>The samples as little-endian bytes, the layout of a 16-bit WAV (and Godot's AudioStreamWav).</summary>
        public byte[] ToLittleEndianBytes()
        {
            var bytes = new byte[Samples.Length * 2];
            for (int i = 0; i < Samples.Length; i++)
            {
                bytes[2 * i] = (byte)(Samples[i] & 0xFF);
                bytes[2 * i + 1] = (byte)((Samples[i] >> 8) & 0xFF);
            }
            return bytes;
        }
    }
}
