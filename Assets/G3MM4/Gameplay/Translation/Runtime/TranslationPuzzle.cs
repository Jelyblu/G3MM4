using System;

namespace G3MM4.Gameplay.Translation.Runtime
{
    /// <summary>
    /// Structured payload for the Translation minigame.
    /// The LLM produces a full puzzle in a single call: a short English source
    /// text, the ordered Spanish word list that forms the correct translation,
    /// and a set of distractor words that must be discarded by the player.
    ///
    /// Narrative framing (G3MM4): the player intercepts corporate communications
    /// in English and must translate them for black-market handlers who operate
    /// in Spanish — translation as espionage, not as classroom drill.
    /// </summary>
    [Serializable]
    public class TranslationPuzzle
    {
        /// <summary>The English text the player must understand.</summary>
        public string source_text;

        /// <summary>
        /// Ordered Spanish words that, concatenated with spaces, form the
        /// correct translation. Each element is a single word or minimal
        /// punctuation token (e.g. "ayer", ",", "anoche.").
        /// </summary>
        public string[] correct_words;

        /// <summary>
        /// Spanish words that look plausible but do NOT belong in the answer.
        /// The player must identify and discard these.
        /// </summary>
        public string[] distractor_words;

        /// <summary>"easy" | "medium" | "hard" — drives Tracer speed and distractor count.</summary>
        public string difficulty;

        /// <summary>
        /// Thematic tag matching Data Shard loadouts:
        /// "corporate" | "street" | "technical" | "medical" | "military".
        /// </summary>
        public string topic_tag;

        // `pattern` forbids whitespace inside a token, forcing the model to
        // emit individual words (one per array element) rather than whole
        // sentences. `maxLength` guards against runaway tokens.
        public const string JsonSchema = @"{
  ""type"": ""object"",
  ""properties"": {
    ""source_text"":      { ""type"": ""string"", ""minLength"": 3, ""maxLength"": 500 },
    ""correct_words"":    {
      ""type"": ""array"",
      ""minItems"": 3,
      ""maxItems"": 60,
      ""items"": { ""type"": ""string"", ""pattern"": ""^\\S+$"", ""maxLength"": 30 }
    },
    ""distractor_words"": {
      ""type"": ""array"",
      ""minItems"": 2,
      ""maxItems"": 10,
      ""items"": { ""type"": ""string"", ""pattern"": ""^\\S+$"", ""maxLength"": 30 }
    },
    ""difficulty"":       { ""type"": ""string"", ""enum"": [""easy"", ""medium"", ""hard""] },
    ""topic_tag"":        { ""type"": ""string"", ""enum"": [""corporate"", ""street"", ""technical"", ""medical"", ""military""] }
  },
  ""required"": [""source_text"", ""correct_words"", ""distractor_words"", ""difficulty"", ""topic_tag""]
}";
    }
}
