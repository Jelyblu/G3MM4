using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using G3MM4.Inference;

namespace G3MM4.Tests.Support
{
    /// <summary>
    /// An on-device runtime whose loads block until the test lets them finish, succeed or throw,
    /// one gate per call, so a load can be held "slow" while the test moves a fake clock.
    /// </summary>
    internal sealed class ScriptedOnDeviceLlm : IOnDeviceLlm
    {
        public readonly ConcurrentQueue<AccelerationBackend> Loads = new ConcurrentQueue<AccelerationBackend>();
        public readonly BlockingCollection<Exception> Outcomes = new BlockingCollection<Exception>();
        public int Disposals;

        /// <summary>Lets the oldest waiting load finish (null) or throw.</summary>
        public void Finish(Exception error = null) => Outcomes.Add(error ?? new NoError());

        public void Load(string modelPath, InferenceConfig config)
        {
            Loads.Enqueue(config.Backend);
            Exception outcome = Outcomes.Take();
            if (outcome is not NoError) throw outcome;
        }

        /// <summary>Overrides the reply ("" = empty); null gives "ok".</summary>
        public string NextReply;
        public bool FailReplies;

        public string Generate(string prompt, InferenceConfig config) =>
            FailReplies ? throw new InvalidOperationException("native error") : NextReply ?? "ok";

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct)
        {
            if (NextReply != null) return NextReply;
            onToken("o");
            onToken("k");
            return "ok";
        }

        public void ResetSession() { }
        public void Dispose() => Interlocked.Increment(ref Disposals);

        private sealed class NoError : Exception { }
    }

    internal sealed class FakeClock
    {
        public TimeSpan Now;
        public TimeSpan Read() => Now;
        public void Advance(double seconds) => Now += TimeSpan.FromSeconds(seconds);
    }
}
