using System;

namespace G3MM4.Inference
{
    /// <summary>
    /// Times one reply: time to first chunk and chunks per second after it. LiteRT-LM streams one
    /// decoded token per chunk, so chunks/s is the decode speed the log calls tokens/s.
    /// </summary>
    public sealed class GenerationTimer
    {
        private readonly Func<TimeSpan> _clock;
        private TimeSpan _start, _first, _end;
        private bool _hasFirst, _ended;

        public GenerationTimer(Func<TimeSpan> clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _start = clock();
        }

        public int Chunks { get; private set; }
        public int Characters { get; private set; }

        public TimeSpan? TimeToFirstToken => _hasFirst ? _first - _start : null;

        public void Chunk(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!_hasFirst) { _first = _clock(); _hasFirst = true; }
            Chunks++;
            Characters = Characters + text.Length;
        }

        public void Finish()
        {
            if (_ended) return;
            _end = _clock();
            _ended = true;
        }

        /// <summary>Chunks after the first one over the time since it; null with fewer than two chunks.</summary>
        public double? TokensPerSecond
        {
            get
            {
                if (!_hasFirst || !_ended || Chunks < 2) return null;
                double seconds = (_end - _first).TotalSeconds;
                return seconds > 0 ? (Chunks - 1) / seconds : null;
            }
        }

        public string Summary(string label)
        {
            string ttft = TimeToFirstToken is TimeSpan t ? $"{t.TotalSeconds:0.00} s" : "none";
            string rate = TokensPerSecond is double r ? $"{r:0.0} tokens/s" : "n/a";
            string total = _ended ? $"{(_end - _start).TotalSeconds:0.00} s" : "unfinished";
            return $"{label}: first token {ttft}, {Chunks} tokens, {rate}, {Characters} chars, total {total}";
        }
    }
}
