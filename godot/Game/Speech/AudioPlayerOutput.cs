using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// Plays synthesized lines on the SpeechService's AudioStreamPlayer, switching its bus to the
    /// speaker's so the bus's effects (default_bus_layout.tres) shape the voice.
    /// </summary>
    public sealed class AudioPlayerOutput : IPcmOutput, System.IDisposable
    {
        private readonly AudioStreamPlayer _player;
        private readonly string _fallbackBus;
        private int _playing;

        public AudioPlayerOutput(AudioStreamPlayer player, string fallbackBus)
        {
            _player = player;
            _fallbackBus = fallbackBus;
            if (GodotObject.IsInstanceValid(_player)) _player.Finished += OnFinished;
        }

        public event System.Action<int> Finished;

        /// <summary>The bus the last line went to; diagnostics read it.</summary>
        public string LastBus { get; private set; } = "";

        public void Play(PcmClip clip, string bus, int volume, int utteranceId)
        {
            if (!GodotObject.IsInstanceValid(_player))
            {
                Finished?.Invoke(utteranceId);
                return;
            }
            // A bus missing from the layout would silently play on Master; ValidateData reports the profile.
            LastBus = AudioServer.GetBusIndex(bus) >= 0 ? bus : _fallbackBus;
            _player.Bus = LastBus;
            _player.VolumeDb = volume <= 0 ? -80f : Mathf.LinearToDb(volume / 100f);
            _player.Stream = new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = clip.SampleRate,
                Stereo = false,
                Data = clip.ToLittleEndianBytes(),
            };
            _playing = utteranceId;
            _player.Play();
        }

        public void Stop()
        {
            _playing = 0;
            if (GodotObject.IsInstanceValid(_player)) _player.Stop();
        }

        public void Dispose()
        {
            Stop();
            if (GodotObject.IsInstanceValid(_player)) _player.Finished -= OnFinished;
        }

        private void OnFinished()
        {
            int id = _playing;
            _playing = 0;
            if (id != 0) Finished?.Invoke(id);
        }
    }
}
