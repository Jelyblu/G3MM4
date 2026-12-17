using System;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// Runs a blocking native-streaming call on a background thread and
    /// marshals every callback (token, complete, error, generating flag)
    /// onto the Godot main thread via the captured
    /// <see cref="SynchronizationContext"/>. Owned by
    /// <see cref="InferenceEngineCore.GenerateResponseStreaming"/>.
    ///
    /// Callers must never touch nodes from a background thread; this
    /// coordinator makes the concrete engines forget about that constraint.
    /// </summary>
    public static class StreamingCallbackCoordinator
    {
        /// <summary>
        /// Start the native streaming call. <paramref name="executeStreamingNative"/>
        /// receives an <c>onToken</c> action that has already been wrapped
        /// to marshal to the main thread; the concrete engine can call it
        /// from any thread.
        /// </summary>
        /// <param name="releaseOnCancel">
        /// When true the request is settled (generating flag cleared, no later callback) as soon as
        /// <paramref name="ct"/> is cancelled, while the native call may keep running to its end
        /// in the background. Ollama uses it so a cancel never has to drop the HTTP connection.
        /// </param>
        public static void Run(
            SynchronizationContext mainThreadCtx,
            Func<Action<string>, CancellationToken, string> executeStreamingNative,
            Action<string> onToken,
            Action<string> onComplete,
            Action<Exception> onError,
            Action<bool> setGeneratingFlag,
            CancellationToken ct,
            bool releaseOnCancel = false)
        {
            if (executeStreamingNative == null) throw new ArgumentNullException(nameof(executeStreamingNative));
            var ctx = mainThreadCtx;
            var gate = new object();
            bool settled = false;

            // Settling and posting the outcome happen under one lock, so a cancel that loses the
            // race to the worker's own outcome still returns only after that outcome (generating
            // flag cleared) has been posted. Without it a Cancel() landing between the two saw the
            // request settled yet the engine still busy, and a new request could be refused.
            void Settle(Action outcome)
            {
                lock (gate)
                {
                    if (settled) return;
                    settled = true;
                    MainThread.Post(ctx, outcome);
                }
            }

            // Registered before the task exists: an already-cancelled token settles right here.
            CancellationTokenRegistration release = releaseOnCancel
                ? ct.Register(() => Settle(() => setGeneratingFlag?.Invoke(false)))
                : default;

            // No token on Task.Run: a task cancelled before a pool thread picks it up never runs
            // its body, and nothing would clear the generating flag. The body checks the token.
            Task.Run(() =>
            {
                try
                {
                    ct.ThrowIfCancellationRequested();
                    string fullResponse = executeStreamingNative(
                        token => MainThread.Post(ctx, () =>
                        {
                            if (!ct.IsCancellationRequested) onToken?.Invoke(token);
                        }),
                        ct);

                    Settle(() =>
                    {
                        setGeneratingFlag?.Invoke(false);
                        // An answer that finished just as the caller cancelled is dropped, like its tokens.
                        if (!ct.IsCancellationRequested) onComplete?.Invoke(fullResponse);
                    });
                }
                catch (OperationCanceledException)
                {
                    Settle(() => setGeneratingFlag?.Invoke(false));
                }
                catch (Exception ex)
                {
                    Settle(() =>
                    {
                        setGeneratingFlag?.Invoke(false);
                        if (onError != null) onError.Invoke(ex);
                        else InferenceLog.Fail($"[InferenceEngine] Streaming error: {ex}");
                    });
                }
                finally
                {
                    release.Dispose();
                }
            });
        }
    }
}
