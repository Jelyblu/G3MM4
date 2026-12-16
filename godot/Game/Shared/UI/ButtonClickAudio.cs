using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Click sound for the button it is a child of. Plays through the <see cref="ButtonClickAudioBus"/>
    /// when the scene has one, otherwise through its own polyphonic player. Drop
    /// res://Scenes/UI/ButtonClickAudio.tscn under any BaseButton to get the game's click.
    /// </summary>
    [GlobalClass]
    public partial class ButtonClickAudio : Node
    {
        [Export] public AudioStream Clip { get; set; }
        [Export(PropertyHint.Range, "0,1")] public float Volume { get; set; } = 0.8f;
        [Export] public Vector2 PitchRange { get; set; } = new(0.94f, 1.06f);
        /// <summary>Fallback when there is no bus; its stream is replaced by a polyphonic one.</summary>
        [Export] public AudioStreamPlayer AudioPlayer { get; set; }

        private BaseButton _button;

        public override void _EnterTree()
        {
            _button = GetParent() as BaseButton;
            if (_button != null) _button.Pressed += PlayClickSound;
        }

        public override void _ExitTree()
        {
            if (_button != null && IsInstanceValid(_button)) _button.Pressed -= PlayClickSound;
            _button = null;
        }

        public override void _Ready()
        {
            if (AudioPlayer != null) AudioPlayer.Stream = new AudioStreamPolyphonic { Polyphony = 4 };
        }

        private void PlayClickSound()
        {
            if (Clip == null) return;
            if (ButtonClickAudioBus.TryPlay(this, Clip, Volume, PitchRange)) return;
            if (AudioPlayer == null || !IsInstanceValid(AudioPlayer)) return;
            ButtonClickAudioBus.PlayOneShotOn(AudioPlayer, Clip, Volume, PitchRange);
        }
    }
}
