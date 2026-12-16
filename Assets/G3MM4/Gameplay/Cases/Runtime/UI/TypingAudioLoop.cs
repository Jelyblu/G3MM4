using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Loops a typing sound clip while text is being generated. Randomises
    /// the audio pitch inside a configurable range on each start so
    /// repeated inspections don't feel identical. Plain class — owned by
    /// UI components as a plain field.
    /// </summary>
    public sealed class TypingAudioLoop
    {
        private readonly AudioSource _source;
        private readonly Vector2 _pitchRange;

        public TypingAudioLoop(AudioSource source, Vector2 pitchRange)
        {
            _source = source;
            _pitchRange = pitchRange;
        }

        public void Start()
        {
            if (_source == null || _source.clip == null) return;
            _source.loop = true;
            _source.pitch = RandomPitch();
            if (!_source.isPlaying) _source.Play();
        }

        public void Stop()
        {
            if (_source != null && _source.isPlaying) _source.Stop();
        }

        private float RandomPitch()
        {
            float min = Mathf.Min(_pitchRange.x, _pitchRange.y);
            float max = Mathf.Max(_pitchRange.x, _pitchRange.y);
            return Mathf.Approximately(min, max) ? min : UnityEngine.Random.Range(min, max);
        }
    }
}
