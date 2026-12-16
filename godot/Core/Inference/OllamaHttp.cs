using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// HTTP plumbing shared by every <see cref="OllamaEngineCore"/>.
    ///
    /// Ollama 0.40.19's runner can stop taking requests for good (until the model unloads) when a
    /// client drops a request while it is being answered. So the engine never drops one: a
    /// cancelled request is abandoned (the caller is released at once) and its answer is read to
    /// the end and discarded. The client is shared and never disposed, so unloading or freeing an
    /// engine cannot cut an abandoned answer short either.
    /// </summary>
    public static class OllamaHttp
    {
        /// <summary>One client for all engines; timeouts are per request.</summary>
        public static readonly HttpClient Client = new HttpClient(CreateHandler())
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        /// <summary>
        /// .NET's default handler keeps reading a disposed, half-read answer for up to 2 s to reuse
        /// the connection, silently. The only answers left half-read now are timed-out ones, and
        /// those should close at once.
        /// </summary>
        public static SocketsHttpHandler CreateHandler() => new SocketsHttpHandler
        {
            ResponseDrainTimeout = TimeSpan.Zero,
            MaxResponseDrainSize = 0
        };

        public static CancellationTokenSource TimeoutAfter(int seconds) =>
            new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(1, seconds)));

        public static TimeoutException TimedOut(string endpoint, int seconds, string model) =>
            new TimeoutException(
                $"Ollama {endpoint} did not answer within {seconds} s. If every request times out, " +
                $"Ollama's runner may be stuck: run `ollama stop {model}` and try again.");

        /// <summary>
        /// Waits for <paramref name="work"/> unless <paramref name="ct"/> is cancelled first, in
        /// which case it throws <see cref="OperationCanceledException"/> at once and leaves the
        /// work running to its end, with its result or failure discarded.
        /// </summary>
        public static async Task<T> AwaitOrAbandon<T>(Task<T> work, CancellationToken ct)
        {
            try
            {
                return await work.WaitAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested && !work.IsCompleted)
            {
                _ = work.ContinueWith(t => _ = t.Exception, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
                throw;
            }
        }
    }
}
