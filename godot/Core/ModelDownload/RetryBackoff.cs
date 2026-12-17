using System;

namespace G3MM4.ModelDownload
{
    /// <summary>Exponential backoff between failed attempts: 1, 2, 4, 8, 16, 30, 30… seconds.</summary>
    public static class RetryBackoff
    {
        public static readonly TimeSpan First = TimeSpan.FromSeconds(1);
        public static readonly TimeSpan Cap = TimeSpan.FromSeconds(30);

        /// <param name="attempt">1 for the first failure.</param>
        public static TimeSpan Delay(int attempt)
        {
            if (attempt < 1) return TimeSpan.Zero;
            double seconds = First.TotalSeconds * Math.Pow(2, Math.Min(attempt - 1, 20));
            return TimeSpan.FromSeconds(Math.Min(seconds, Cap.TotalSeconds));
        }
    }
}
