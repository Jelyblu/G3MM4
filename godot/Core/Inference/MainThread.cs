using System;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>Posts work to the captured main-thread context.</summary>
    public static class MainThread
    {
        /// <summary>
        /// Queues <paramref name="action"/> on <paramref name="context"/>. Without a context
        /// (plain unit tests, no engine loop) it runs inline on the calling thread instead of
        /// throwing, which is the only behavior Unity's version did not have.
        /// </summary>
        public static void Post(SynchronizationContext context, Action action)
        {
            if (action == null) return;
            if (context == null) action();
            else context.Post(_ => action(), null);
        }
    }
}
