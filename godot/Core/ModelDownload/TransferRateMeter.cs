using System.Collections.Generic;

namespace G3MM4.ModelDownload
{
    /// <summary>
    /// Speed over the last few seconds and the time left. A sliding window instead of a whole-run
    /// average, so a resumed download or a phone moving between networks shows the speed of now.
    /// </summary>
    public sealed class TransferRateMeter
    {
        private readonly Queue<(double time, long bytes)> _samples = new Queue<(double, long)>();
        private readonly double _window;

        public TransferRateMeter(double windowSeconds = 5.0) { _window = windowSeconds; }

        public void Reset() => _samples.Clear();

        /// <param name="time">Seconds on any monotonic clock.</param>
        /// <param name="totalBytes">Bytes on disk so far (not per connection).</param>
        public void Add(double time, long totalBytes)
        {
            _samples.Enqueue((time, totalBytes));
            while (_samples.Count > 2 && time - _samples.Peek().time > _window) _samples.Dequeue();
        }

        /// <summary>Bytes per second, or -1 until half a second of samples exists.</summary>
        public double BytesPerSecond
        {
            get
            {
                if (_samples.Count < 2) return -1;
                var first = _samples.Peek();
                (double time, long bytes) last = default;
                foreach (var s in _samples) last = s;
                double dt = last.time - first.time;
                return dt < 0.5 ? -1 : (last.bytes - first.bytes) / dt;
            }
        }

        /// <summary>Seconds left for <paramref name="remainingBytes"/>, or -1 when the speed is unknown or zero.</summary>
        public double EtaSeconds(long remainingBytes)
        {
            double rate = BytesPerSecond;
            return rate <= 0 ? -1 : remainingBytes / rate;
        }
    }
}
