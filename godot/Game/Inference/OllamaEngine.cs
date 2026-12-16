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
        private string _ollamaUrl = "http://localhost:11434";
        private string _ollamaModel = "gemma4:e2b";
        private int _timeoutSeconds = 120;

        // Setters reach the live core: Unity read these fields on every request (URL, model) or
        // load (timeout), so a change after entering the tree must still take effect.

        /// <summary>Base URL of the local Ollama server.</summary>
        [ExportGroup("Ollama Settings")]
        [Export]
        public string OllamaUrl
        {
            get => _ollamaUrl;
            set { _ollamaUrl = value; if (Core is OllamaEngineCore c) c.OllamaUrl = value; }
        }

        /// <summary>Model tag as shown by `ollama list` (e.g. gemma4:e2b).</summary>
        [Export]
        public string OllamaModel
        {
            get => _ollamaModel;
            set { _ollamaModel = value; if (Core is OllamaEngineCore c) c.OllamaModel = value; }
        }

        /// <summary>Per-request timeout in seconds (generation can be slow on CPU). Applied from the next request.</summary>
        [Export]
        public int TimeoutSeconds
        {
            get => _timeoutSeconds;
            set { _timeoutSeconds = value; if (Core is OllamaEngineCore c) c.TimeoutSeconds = value; }
        }

        protected override InferenceEngineCore CreateCore() => CreateOllamaCore();

        protected OllamaEngineCore CreateOllamaCore() => new OllamaEngineCore
        {
            OllamaUrl = OllamaUrl,
            OllamaModel = OllamaModel,
            TimeoutSeconds = TimeoutSeconds
        };
    }
}
