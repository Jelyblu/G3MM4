using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>Fake engine with canned answers, to work on UI without a model. See <see cref="StubEngineCore"/>.</summary>
    [GlobalClass]
    public partial class StubEngine : InferenceEngineBase
    {
        /// <summary>Simulated delay in ms between tokens.</summary>
        [ExportGroup("Stub Settings")]
        [Export] public int TokenDelayMs { get; set; } = 45;

        protected override InferenceEngineCore CreateCore() => new StubEngineCore { TokenDelayMs = TokenDelayMs };
    }
}
