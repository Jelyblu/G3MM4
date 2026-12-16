using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Loops a typing sound clip while text is being generated. Randomises
    /// the audio pitch inside a configurable range on each start so
    /// repeated inspections don't feel identical. Plain class — owned by
    /// UI nodes as a plain field.
    /// Unity set <c>AudioSource.loop</c> on the player. Godot keeps the loop flag on the
    /// stream, which every player of the clip shares, so the clip is imported with
    /// <c>loop=true</c> instead of being changed here (the typing clip loops wherever Unity used it).
    /// </summary>
    public sealed class TypingAudioLoop
    {
        private readonly AudioStreamPlayer _source;
        private readonly Vector2 _pitchRange;

        public TypingAudioLoop(AudioStreamPlayer source, Vector2 pitchRange)
        {
            _source = source;
            _pitchRange = pitchRange;
        }

        public void Start()
        {
            if (!IsUsable()) return;
            _source.PitchScale = RandomPitch();
            if (!_source.Playing) _source.Play();
        }

        public void Stop()
        {
            if (IsUsable() && _source.Playing) _source.Stop();
        }

        private bool IsUsable() => _source != null && GodotObject.IsInstanceValid(_source);

        private float RandomPitch()
        {
            float min = Mathf.Min(_pitchRange.X, _pitchRange.Y);
            float max = Mathf.Max(_pitchRange.X, _pitchRange.Y);
            return Mathf.IsEqualApprox(min, max) ? min : (float)GD.RandRange(min, max);
        }
    }
}
