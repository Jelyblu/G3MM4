using System.Globalization;
using System.Text;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Builds the JSON request bodies that Ollama's <c>/api/generate</c>
    /// endpoint expects. Kept separate from <see cref="OllamaEngine"/> so
    /// the engine stays focused on HTTP orchestration and lifecycle.
    /// </summary>
    public static class OllamaRequestBuilder
    {
        /// <summary>
        /// Plain generate request. Set <paramref name="stream"/> true for
        /// newline-delimited token streaming; false for a single blocking
        /// response.
        /// </summary>
        public static string BuildGenerate(
            string model, string prompt, bool stream, InferenceConfig config)
        {
            var sb = new StringBuilder(prompt.Length + 256);
            sb.Append('{');
            AppendModelAndPrompt(sb, model, prompt);
            sb.Append("\"stream\":").Append(stream ? "true" : "false").Append(',');
            AppendOptions(sb, config);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>
        /// Structured-output request using Ollama's <c>format</c> field to
        /// carry a JSON Schema. Ollama applies grammar-constrained decoding
        /// server-side when the model's vocabulary supports it.
        /// </summary>
        public static string BuildStructured(
            string model, string prompt, string jsonSchema, InferenceConfig config)
        {
            var sb = new StringBuilder(prompt.Length + jsonSchema.Length + 256);
            sb.Append('{');
            AppendModelAndPrompt(sb, model, prompt);
            sb.Append("\"stream\":false,");
            // `format` accepts a raw JSON Schema object — embed it inline.
            sb.Append("\"format\":").Append(jsonSchema).Append(',');
            AppendOptions(sb, config);
            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendModelAndPrompt(StringBuilder sb, string model, string prompt)
        {
            sb.Append("\"model\":\"").Append(OllamaJson.Escape(model)).Append("\",");
            sb.Append("\"prompt\":\"").Append(OllamaJson.Escape(prompt)).Append("\",");
        }

        private static void AppendOptions(StringBuilder sb, InferenceConfig config)
        {
            sb.Append("\"options\":{");
            sb.Append("\"temperature\":")
              .Append(config.Temperature.ToString(CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"top_k\":").Append(config.TopK).Append(',');
            sb.Append("\"num_predict\":").Append(config.MaxTokens);
            if (config.RandomSeed != 0)
                sb.Append(",\"seed\":").Append(config.RandomSeed);
            sb.Append('}');
        }
    }
}
