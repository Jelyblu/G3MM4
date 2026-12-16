using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Prompt-engineering fallback for structured LLM output. Wraps the user
    /// prompt with a schema instruction, calls the raw text-completion
    /// delegate, extracts the first balanced JSON object from the response,
    /// and retries up to <c>maxAttempts</c> times feeding parse errors back
    /// to the model. Used by <see cref="InferenceEngineBase"/> when the
    /// concrete engine has no native grammar-constrained decoding.
    /// </summary>
    public static class StructuredOutputRetryLoop
    {
        public const int DefaultMaxAttempts = 3;

        /// <summary>
        /// Run the augment/parse/retry loop until success or exhaustion.
        /// <paramref name="executeRaw"/> is the raw text completion path
        /// (typically <c>Task.Run(() =&gt; GenerateResponseNative(prompt), ct)</c>).
        /// <paramref name="setGeneratingFlag"/> lets the caller mirror the
        /// in-flight state onto its own property (e.g. <c>IsGenerating</c>).
        /// </summary>
        public static async Task<T> RunAsync<T>(
            string userPrompt,
            string jsonSchema,
            Func<string, CancellationToken, Task<string>> executeRaw,
            Action<bool> setGeneratingFlag,
            CancellationToken ct,
            int maxAttempts = DefaultMaxAttempts)
        {
            if (executeRaw == null) throw new ArgumentNullException(nameof(executeRaw));

            string lastError = null;
            string lastRaw = null;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();

                string augmented = BuildAugmentedPrompt(userPrompt, jsonSchema, lastError, lastRaw);

                setGeneratingFlag?.Invoke(true);
                string raw;
                try { raw = await executeRaw(augmented, ct); }
                finally { setGeneratingFlag?.Invoke(false); }

                string json = ExtractJsonObject(raw);
                if (json != null)
                {
                    try { return JsonUtility.FromJson<T>(json); }
                    catch (Exception ex) { lastError = ex.Message; lastRaw = json; }
                }
                else
                {
                    lastError = "Response did not contain a JSON object.";
                    lastRaw = raw;
                }

                Debug.LogWarning(
                    $"[StructuredOutputRetryLoop] Attempt {attempt}/{maxAttempts} failed: {lastError}");
            }

            throw new FormatException(
                $"Failed to produce valid {typeof(T).Name} after {maxAttempts} attempts. " +
                $"Last error: {lastError}. Last output: {lastRaw}");
        }

        /// <summary>Wrap the user prompt with schema instructions and (if any) retry context.</summary>
        public static string BuildAugmentedPrompt(
            string userPrompt, string jsonSchema, string previousError, string previousRaw)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Respond with ONLY a single JSON object matching this schema.");
            sb.AppendLine("Do not add commentary, markdown fences, or explanations.");
            sb.AppendLine();
            sb.AppendLine("Schema:");
            sb.AppendLine(jsonSchema);
            sb.AppendLine();

            if (!string.IsNullOrEmpty(previousError))
            {
                sb.AppendLine("Your previous response failed to parse:");
                sb.AppendLine(previousRaw);
                sb.AppendLine($"Error: {previousError}");
                sb.AppendLine("Try again, outputting ONLY valid JSON.");
                sb.AppendLine();
            }

            sb.AppendLine("Task:");
            sb.AppendLine(userPrompt);
            return sb.ToString();
        }

        /// <summary>
        /// Extract the first balanced JSON object from the model's raw output.
        /// Tolerates markdown fences or leading/trailing prose that the model
        /// added despite instructions to the contrary.
        /// </summary>
        public static string ExtractJsonObject(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;

            int start = raw.IndexOf('{');
            if (start < 0) return null;

            int depth = 0;
            bool inString = false;
            bool escape = false;

            for (int i = start; i < raw.Length; i++)
            {
                char c = raw[i];
                if (escape) { escape = false; continue; }
                if (c == '\\') { escape = true; continue; }
                if (c == '"') { inString = !inString; continue; }
                if (inString) continue;

                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return raw.Substring(start, i - start + 1);
                }
            }
            return null;
        }
    }
}
