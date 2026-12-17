using System;
using System.Collections.Concurrent;
using System.Threading;
using G3MM4.Inference;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Fake on-device runtime for ModelPreloadCheck: each load reports the plugin's stages and then
    /// blocks until the check lets it finish or fail, so a "slow" load can be watched on screen.
    /// Replies stream a fixed line, or come back empty on GPU when <see cref="EmptyGpuReplies"/> is set.
    /// </summary>
    public sealed class ScriptedDeviceLlm : IOnDeviceLlm, IReportsLoadStage
    {
        public const string Reply = "Marius responde por el enlace.";

        private readonly SynchronizationContext _main = SynchronizationContext.Current;
        private readonly BlockingCollection<string> _outcomes = new BlockingCollection<string>();
        private int _loads, _disposals;
        private volatile bool _onGpu;

        /// <summary>A GPU that loads but cannot answer: replies on GPU are empty.</summary>
        public volatile bool EmptyGpuReplies;

        public Action<string> StageReported { get; set; }
        public readonly ConcurrentQueue<AccelerationBackend> Backends = new ConcurrentQueue<AccelerationBackend>();
        public int Loads => Volatile.Read(ref _loads);
        public int Disposals => Volatile.Read(ref _disposals);

        /// <summary>Lets the waiting load succeed (null) or fail with <paramref name="error"/>.</summary>
        public void Finish(string error = null) => _outcomes.Add(error ?? "");

        public void Load(string modelPath, InferenceConfig config)
        {
            Interlocked.Increment(ref _loads);
            _onGpu = false;
            Backends.Enqueue(config.Backend);
            Post("engine");
            Thread.Sleep(50);
            Post("model");
            string outcome = _outcomes.Take();
            if (outcome.Length > 0) throw new InvalidOperationException(outcome);
            _onGpu = config.Backend == AccelerationBackend.GPU;
        }

        public string Generate(string prompt, InferenceConfig config) => _onGpu && EmptyGpuReplies ? "" : Reply;

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct)
        {
            if (_onGpu && EmptyGpuReplies) return "";
            foreach (string word in Reply.Split(' '))
            {
                ct.ThrowIfCancellationRequested();
                Thread.Sleep(20);
                onToken(word + " ");
            }
            return Reply;
        }

        public void ResetSession() { }

        public void Dispose() => Interlocked.Increment(ref _disposals);

        private void Post(string stage) => _main?.Post(_ => StageReported?.Invoke(stage), null);
    }
}
