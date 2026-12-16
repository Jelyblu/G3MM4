using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Engine node backed by a local Ollama server (desktop and editor). Structured output
    /// uses Ollama's grammar-constrained <c>format</c>. See <see cref="OllamaEngineCore"/>.
    /// </summary>
    [GlobalClass]
    public partial class OllamaEngine : InferenceEngineBase
    {
        /// <summary>Base URL of the local Ollama server.</summary>
        [ExportGroup("Ollama Settings")]
        [Export] public string OllamaUrl { get; set; } = "http://localhost:11434";

        /// <summary>Model tag as shown by `ollama list` (e.g. gemma4:e2b).</summary>
        [Export] public string OllamaModel { get; set; } = "gemma4:e2b";

        /// <summary>Request timeout in seconds (generation can be slow on CPU).</summary>
        [Export] public int TimeoutSeconds { get; set; } = 120;

        protected override InferenceEngineCore CreateCore() => CreateOllamaCore();

        protected OllamaEngineCore CreateOllamaCore() => new OllamaEngineCore
        {
            OllamaUrl = OllamaUrl,
            OllamaModel = OllamaModel,
            TimeoutSeconds = TimeoutSeconds
        };
    }
}
