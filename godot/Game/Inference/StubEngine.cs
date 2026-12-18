using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>Fake engine with canned answers, to work on UI without a model. See <see cref="StubEngineCore"/>.</summary>
    [GlobalClass]
    public partial class StubEngine : InferenceEngineBase
    {
        private int _tokenDelayMs = 45;

        /// <summary>Simulated delay in ms between tokens. Reaches the live core, so a change applies to the next request.</summary>
        [ExportGroup("Stub Settings")]
        [Export]
        public int TokenDelayMs
        {
            get => _tokenDelayMs;
            set { _tokenDelayMs = value; if (Core is StubEngineCore c) c.TokenDelayMs = value; }
        }

        protected override InferenceEngineCore CreateCore() => new StubEngineCore { TokenDelayMs = TokenDelayMs };
    }
}
