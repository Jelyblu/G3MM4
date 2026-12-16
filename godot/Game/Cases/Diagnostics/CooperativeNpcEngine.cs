using System;
using System.Threading;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>
    /// Test-only engine for flow tests: every structured answer is an NPC that cooperates fully
    /// (<c>tension_level</c> 1), so an interrogation reaches success through the UI's own turn loop
    /// in a handful of turns. The small live model moves cooperation a few hundredths per turn,
    /// too slowly for an automated run.
    /// </summary>
    [GlobalClass]
    public partial class CooperativeNpcEngine : InferenceEngineBase
    {
        protected override InferenceEngineCore CreateCore() => new CooperativeNpcEngineCore();

        private sealed class CooperativeNpcEngineCore : InferenceEngineCore
        {
            private const string Answer =
                "{\"npc_dialogue\": \"Fine. You have done your homework. Ask, and I will answer.\", " +
                "\"tension_level\": 1.0, \"grammar_feedback\": \"\"}";

            protected override bool RequiresModelFile => false;
            protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config) { }
            protected override void UnloadModelNative() { }
            protected override string GenerateResponseNative(string prompt) => Answer;

            protected override string GenerateResponseStreamingNative(string prompt, Action<string> onToken, CancellationToken ct)
            {
                onToken?.Invoke(Answer);
                return Answer;
            }

            protected override void ResetSessionNative() { }
        }
    }
}
