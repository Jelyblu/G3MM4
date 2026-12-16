using System.Text.Json;
using System.Text.Json.Serialization;

namespace G3MM4.Inference
{
    /// <summary>
    /// Replaces Unity's <c>JsonUtility.FromJson</c> for structured LLM output. Keeps its leniency:
    /// public fields are read (DTOs ported from Unity keep their <c>npc_dialogue</c>-style fields),
    /// names match case-sensitively, unknown members are ignored, missing members keep their
    /// default or initializer value, and enums take any integer without validation.
    /// </summary>
    public static class LenientJson
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = false,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: true) }
        };

        /// <summary>Throws <see cref="JsonException"/> on malformed JSON or a value of the wrong type.</summary>
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);

        public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);
    }
}
