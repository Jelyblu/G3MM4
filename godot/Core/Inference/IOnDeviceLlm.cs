using System;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>
    /// Blocking facade over an on-device runtime reached through a Godot Android plugin
    /// (LiteRT-LM or MediaPipe). Every method is called from <see cref="InferenceEngineCore"/>'s
    /// worker threads, never from the main thread.
    /// </summary>
    public interface IOnDeviceLlm : IDisposable
    {
        void Load(string modelPath, InferenceConfig config);

        string Generate(string prompt, InferenceConfig config);

        /// <summary>Streams chunks to <paramref name="onToken"/> and returns the whole answer.</summary>
        string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct);

        /// <summary>Drops any open conversation; the next request starts clean.</summary>
        void ResetSession();
    }
}
