using System;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Structured output returned by the LLM during an interrogation / negotiation
    /// turn. Mirrors the "duelo dialectal" contract from the G3MM4 GDD:
    /// the model answers narratively, scores tension, and offers grammar feedback
    /// — all in one shot, so gameplay systems can react deterministically.
    /// </summary>
    [Serializable]
    public class InterrogationResponse
    {
        /// <summary>The NPC's in-character reply to the player.</summary>
        public string npc_dialogue;

        /// <summary>
        /// Delta applied to the trust/alert bar this turn.
        /// Range: -1.0 (fully hostile) … +1.0 (fully persuaded).
        /// </summary>
        public float tension_level;

        /// <summary>
        /// Short correction if the player's input had a grammar mistake.
        /// Empty string when the player's grammar was correct.
        /// </summary>
        public string grammar_feedback;

        /// <summary>
        /// JSON Schema describing this DTO. Passed to IInferenceEngine
        /// so the engine can constrain the model's output.
        /// Kept as a string constant (not generated) to avoid reflection
        /// overhead and to stay readable.
        /// </summary>
        public const string JsonSchema = @"{
  ""type"": ""object"",
  ""properties"": {
    ""npc_dialogue"": { ""type"": ""string"" },
    ""tension_level"": { ""type"": ""number"", ""minimum"": -1, ""maximum"": 1 },
    ""grammar_feedback"": { ""type"": ""string"" }
  },
  ""required"": [""npc_dialogue"", ""tension_level"", ""grammar_feedback""]
}";
    }
}
