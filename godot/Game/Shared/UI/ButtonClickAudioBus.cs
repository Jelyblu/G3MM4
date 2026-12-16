using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// One shared player for UI clicks, so a sound survives its button being hidden or freed by the
    /// click itself. Plays one-shots that overlap, each with its own volume and pitch, like Unity's
    /// AudioSource.PlayOneShot.
    /// </summary>
    [GlobalClass]
    public partial class ButtonClickAudioBus : AudioStreamPlayer
    {
        public const string Group = "button_click_audio_bus";

        private static ButtonClickAudioBus _instance;
        private static readonly System.Random Random = new();
        private static readonly StringName SilentAtMeta = "_one_shots_silent_at_msec";

        public override void _EnterTree()
        {
            _instance = this;
            AddToGroup(Group);
            Stream = new AudioStreamPolyphonic { Polyphony = 8 };
        }

        public override void _ExitTree()
        {
            if (_instance == this) _instance = null;
        }

        /// <summary>Plays through the scene's bus; false when there is none, so the caller can play it itself.</summary>
        public static bool TryPlay(Node context, AudioStream clip, float volume, Vector2 pitchRange)
        {
            if (clip == null) return false;
            if (_instance == null || !IsInstanceValid(_instance))
                _instance = context?.GetTree()?.GetFirstNodeInGroup(Group) as ButtonClickAudioBus;
            if (_instance == null) return false;
            return _instance.PlayOneShot(clip, volume, pitchRange);
        }

        /// <summary>Plays a one-shot on <paramref name="player"/>, which needs an AudioStreamPolyphonic stream.</summary>
        public static bool PlayOneShotOn(AudioStreamPlayer player, AudioStream clip, float volume, Vector2 pitchRange)
        {
            if (!player.Playing) player.Play();
            if (player.GetStreamPlayback() is not AudioStreamPlaybackPolyphonic playback) return false;
            float pitch = UIMotionMath.RandomPitch(pitchRange.X, pitchRange.Y, Random);
            playback.PlayStream(clip, 0f, Mathf.LinearToDb(volume), pitch);
            StopWhenSilent(player, clip.GetLength() / Mathf.Max(pitch, 0.01f));
            return true;
        }

        // A polyphonic player keeps running once started, and a running playback still
        // holds its streams at quit (reported as leaked instances). Stop it once the
        // last overlapping one-shot has ended; the next click starts it again.
        private static void StopWhenSilent(AudioStreamPlayer player, double seconds)
        {
            if (!player.IsInsideTree()) return;
            seconds = (seconds > 0 ? seconds : 1.0) + 0.1;
            ulong until = Time.GetTicksMsec() + (ulong)(seconds * 1000);
            ulong pending = player.HasMeta(SilentAtMeta) ? player.GetMeta(SilentAtMeta).AsUInt64() : 0;
            if (until > pending) player.SetMeta(SilentAtMeta, until);
            ArmStop(player, seconds);
        }

        private static void ArmStop(AudioStreamPlayer player, double seconds)
        {
            player.GetTree().CreateTimer(seconds, processAlways: true, ignoreTimeScale: true).Timeout += () =>
            {
                if (!IsInstanceValid(player) || !player.IsInsideTree() || !player.HasMeta(SilentAtMeta)) return;
                ulong now = Time.GetTicksMsec(), silentAt = player.GetMeta(SilentAtMeta).AsUInt64();
                // Not silent yet: a later one-shot moved the mark, or this timer ran a little early.
                if (now < silentAt) { ArmStop(player, (silentAt - now) / 1000.0); return; }
                player.RemoveMeta(SilentAtMeta);
                player.Stop();
            };
        }

        private bool PlayOneShot(AudioStream clip, float volume, Vector2 pitchRange) =>
            PlayOneShotOn(this, clip, volume, pitchRange);
    }
}
