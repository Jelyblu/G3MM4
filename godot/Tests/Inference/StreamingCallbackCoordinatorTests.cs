using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using NUnit.Framework;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// Cancellation edges of the streaming coordinator: a cancel before the worker starts (the
    /// gate message cancels the card's request about 1 ms in) and the early release Ollama uses.
    /// </summary>
    public class StreamingCallbackCoordinatorTests
    {
        private sealed class Outcome
        {
            public readonly TaskCompletionSource<bool> FlagCleared = new TaskCompletionSource<bool>();
            public int NativeCalls;
            public int Completions;
            public int Errors;
            public volatile bool Generating = true;
        }

        private static void Run(Outcome o, Func<Action<string>, CancellationToken, string> native,
                                CancellationToken ct, bool releaseOnCancel)
        {
            StreamingCallbackCoordinator.Run(
                null,
                (onToken, token) => { Interlocked.Increment(ref o.NativeCalls); return native(onToken, token); },
                _ => { },
                _ => Interlocked.Increment(ref o.Completions),
                _ => Interlocked.Increment(ref o.Errors),
                generating => { o.Generating = generating; if (!generating) o.FlagCleared.TrySetResult(true); },
                ct,
                releaseOnCancel);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task AlreadyCancelled_ClearsTheFlagAndNeverCallsNative(bool releaseOnCancel)
        {
            for (int i = 0; i < 200; i++)
            {
                var o = new Outcome();
                Run(o, (_, _) => "never", new CancellationToken(true), releaseOnCancel);
                Assert.IsTrue(await Task.WhenAny(o.FlagCleared.Task, Task.Delay(5000)) == o.FlagCleared.Task,
                    $"run {i}: the generating flag stayed set");
                await Task.Delay(1);
                Assert.AreEqual(0, o.NativeCalls, "nothing must be sent for a request cancelled before it started");
                Assert.AreEqual(0, o.Completions + o.Errors);
            }
        }

        [Test]
        public async Task CancelRightAfterStart_AlwaysClearsTheFlag()
        {
            for (int i = 0; i < 500; i++)
            {
                var o = new Outcome();
                using var cts = new CancellationTokenSource();
                Run(o, (_, token) => { token.ThrowIfCancellationRequested(); return "x"; }, cts.Token, false);
                cts.Cancel();
                Assert.IsTrue(await Task.WhenAny(o.FlagCleared.Task, Task.Delay(5000)) == o.FlagCleared.Task,
                    $"run {i}: the generating flag stayed set");
            }
        }

        [Test]
        public async Task ReleaseOnCancel_SettlesAtOnceAndIgnoresTheLateEnd()
        {
            var o = new Outcome();
            var finishNative = new ManualResetEventSlim();
            var nativeDone = new TaskCompletionSource<bool>();
            using var cts = new CancellationTokenSource();

            Run(o, (onToken, token) =>
            {
                onToken("a");
                finishNative.Wait(5000);
                onToken("late");
                nativeDone.SetResult(true);
                return "a late";
            }, cts.Token, true);

            await Task.Delay(50);
            cts.Cancel();
            Assert.IsTrue(o.FlagCleared.Task.IsCompleted, "the flag clears when the cancel lands, not when native ends");
            Assert.IsFalse(nativeDone.Task.IsCompleted, "native is still reading");

            o.Generating = true; // a new request took the engine
            finishNative.Set();
            await nativeDone.Task;
            await Task.Delay(50);

            Assert.IsTrue(o.Generating, "the abandoned request must not clear the next one's flag");
            Assert.AreEqual(0, o.Completions + o.Errors);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CancelAsTheAnswerEnds_ClearsTheFlagWithoutCompleting(bool releaseOnCancel)
        {
            var o = new Outcome();
            using var cts = new CancellationTokenSource();

            // The answer is whole when the cancel lands, before the worker posts its outcome.
            Run(o, (_, _) => { cts.Cancel(); return "whole"; }, cts.Token, releaseOnCancel);

            Assert.IsTrue(await Task.WhenAny(o.FlagCleared.Task, Task.Delay(5000)) == o.FlagCleared.Task);
            await Task.Delay(20);
            Assert.AreEqual(0, o.Completions + o.Errors, "a cancelled caller gets no onComplete");
        }
    }
}
