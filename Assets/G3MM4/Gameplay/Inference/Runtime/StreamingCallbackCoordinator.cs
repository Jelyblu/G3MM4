using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Runs a blocking native-streaming call on a background thread and
    /// marshals every callback (token, complete, error, generating flag)
    /// onto the Unity main thread via the captured
    /// <see cref="SynchronizationContext"/>. Owned by
    /// <see cref="InferenceEngineBase.GenerateResponseStreaming"/>.
    ///
    /// Runtime callers must never touch Unity APIs from a background
    /// thread; this coordinator makes the concrete engines forget about
    /// that constraint.
    /// </summary>
    public static class StreamingCallbackCoordinator
    {
        /// <summary>
        /// Start the native streaming call. <paramref name="executeStreamingNative"/>
        /// receives an <c>onToken</c> action that has already been wrapped
        /// to marshal to the main thread; the concrete engine can call it
        /// from any thread.
        /// </summary>
        public static void Run(
            SynchronizationContext mainThreadCtx,
            Func<Action<string>, CancellationToken, string> executeStreamingNative,
            Action<string> onToken,
            Action<string> onComplete,
            Action<Exception> onError,
            Action<bool> setGeneratingFlag,
            CancellationToken ct)
        {
            if (executeStreamingNative == null) throw new ArgumentNullException(nameof(executeStreamingNative));
            var ctx = mainThreadCtx;

            Task.Run(() =>
            {
                try
                {
                    string fullResponse = executeStreamingNative(
                        token => ctx.Post(_ => onToken?.Invoke(token), null),
                        ct);

                    ctx.Post(_ =>
                    {
                        setGeneratingFlag?.Invoke(false);
                        onComplete?.Invoke(fullResponse);
                    }, null);
                }
                catch (OperationCanceledException)
                {
                    ctx.Post(_ => setGeneratingFlag?.Invoke(false), null);
                }
                catch (Exception ex)
                {
                    ctx.Post(_ =>
                    {
                        setGeneratingFlag?.Invoke(false);
                        if (onError != null) onError.Invoke(ex);
                        else Debug.LogError($"[InferenceEngine] Streaming error: {ex}");
                    }, null);
                }
            }, ct);
        }
    }
}
