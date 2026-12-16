using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Chat
{
    /// <summary>
    /// Drop into any scene to get the whole Gemma chat stack: instances <see cref="ChatScene"/>
    /// (a <see cref="GemmaEngine"/> with the chat UI and manager) and hands it these settings.
    /// GemmaEngine picks the runtime itself: Ollama on desktop, LiteRT-LM on Android.
    /// </summary>
    public partial class GemmaChatBootstrap : Node
    {
        /// <summary>Model file relative to res:// or user:// (e.g. Models/gemma3-1b-int4.task).</summary>
        [ExportGroup("Model")]
        [Export] public string ModelFile { get; set; } = "Models/gemma3-1b-int4.task";

        [ExportGroup("Inference")]
        [Export] public int MaxTokens { get; set; } = 2048;
        [Export] public float Temperature { get; set; } = 0.8f;
        [Export] public int TopK { get; set; } = 40;
        [Export] public int RandomSeed { get; set; }
        [Export] public AccelerationBackend Backend { get; set; } = AccelerationBackend.Auto;

        /// <summary>Base URL of the local Ollama server.</summary>
        [ExportGroup("Editor Engine")]
        [Export] public string OllamaUrl { get; set; } = "http://localhost:11434";

        /// <summary>Ollama model tag (as shown by `ollama list`).</summary>
        [Export] public string OllamaModel { get; set; } = "gemma4:e2b";

        [ExportGroup("Scene")]
        [Export] public PackedScene ChatScene { get; set; }

        public override void _Ready()
        {
            // Typed settings before AddChild replace Unity's SetPrivateField: the engine reads
            // them when it enters the tree.
            var engine = ChatScene.Instantiate<GemmaEngine>();
            engine.OllamaUrl = OllamaUrl;
            engine.OllamaModel = OllamaModel;
            engine.ModelFileName = ModelFile;
            engine.MaxTokens = MaxTokens;
            engine.Temperature = Temperature;
            engine.TopK = TopK;
            engine.RandomSeed = RandomSeed;
            engine.Backend = Backend;
            engine.LoadOnStart = true;
            AddChild(engine);
        }
    }
}
