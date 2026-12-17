using System;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>
    /// Wraps the on-device runtime to catch a GPU that loads but cannot answer: while the model
    /// runs on GPU, every reply arms <see cref="Marker"/> (so a native crash inside it is seen at
    /// the next launch), and a reply that throws or comes back empty raises
    /// <see cref="GpuReplyFailed"/> (on the worker thread), so the owner can move to CPU.
    /// </summary>
    public sealed class GpuWatchLlm : IOnDeviceLlm
    {
        private readonly IOnDeviceLlm _inner;
        private volatile bool _onGpu;

        public GpuWatchLlm(IOnDeviceLlm inner) => _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        public IOnDeviceLlm Inner => _inner;
        public CallMarker Marker { get; set; }
        public Action<string> GpuReplyFailed { get; set; }
        public bool OnGpu => _onGpu;

        public void Load(string modelPath, InferenceConfig config)
        {
            _onGpu = false;
            _inner.Load(modelPath, config);
            _onGpu = config.Backend == AccelerationBackend.GPU;
        }

        public string Generate(string prompt, InferenceConfig config) =>
            Watch(() => _inner.Generate(prompt, config), CancellationToken.None);

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct) =>
            Watch(() => _inner.GenerateStreaming(prompt, config, onToken, ct), ct);

        public void ResetSession() => _inner.ResetSession();

        public void Dispose()
        {
            _onGpu = false;
            _inner.Dispose();
        }

        private string Watch(Func<string> reply, CancellationToken ct)
        {
            if (!_onGpu) return reply();
            Marker?.Arm("GPU reply");
            try
            {
                string text = reply();
                if (string.IsNullOrWhiteSpace(text) && !ct.IsCancellationRequested)
                    GpuReplyFailed?.Invoke("the GPU reply came back empty");
                return text;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested) GpuReplyFailed?.Invoke($"the GPU reply failed: {ex.Message}");
                throw;
            }
            finally { Marker?.Disarm(); }
        }
    }
}
