using System;
using System.Threading;

namespace G3MM4.Inference
{
    /// <summary>The native bridge a concrete engine implements, kept apart from the dispatch logic.</summary>
    public abstract partial class InferenceEngineCore
    {
        /// <summary>Initialise the native runtime with the model file. Called on a background thread.</summary>
        protected abstract void LoadModelNative(string absoluteModelPath, InferenceConfig config);

        /// <summary>Release all native resources.</summary>
        protected abstract void UnloadModelNative();

        /// <summary>Blocking full-response generation. Called on a background thread.</summary>
        protected abstract string GenerateResponseNative(string prompt);

        /// <summary>
        /// Blocking streaming generation on a background thread. <paramref name="onToken"/> is
        /// already marshalled to the main thread. Returns the complete response.
        /// </summary>
        protected abstract string GenerateResponseStreamingNative(
            string prompt, Action<string> onToken, CancellationToken ct);

        /// <summary>Clear conversation / KV-cache state in the native runtime.</summary>
        protected abstract void ResetSessionNative();

        /// <summary>
        /// True when a cancelled stream should free the engine as soon as the cancel lands, while
        /// the native call finishes in the background (Ollama). False waits for the native call
        /// to stop, which on-device runtimes need before they take the next request.
        /// </summary>
        protected virtual bool ReleaseOnCancel => false;

        /// <summary>False in engines that talk to an external runtime (Ollama) or fake one (Stub).</summary>
        protected virtual bool RequiresModelFile => true;

        /// <summary>Lets an engine load a different file per platform (Gemma on Android).</summary>
        protected virtual string PlatformModelFileName(string configured) => configured;
    }
}
