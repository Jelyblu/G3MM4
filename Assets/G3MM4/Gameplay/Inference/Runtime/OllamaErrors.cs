using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Error handling for the Ollama HTTP client: turns non-2xx responses
    /// into <see cref="HttpRequestException"/> with the response body
    /// included for diagnosis, and classifies which errors should fall
    /// back from Ollama's native structured-output to the base
    /// prompt-and-retry loop.
    /// </summary>
    public static class OllamaErrors
    {
        public static void ThrowIfError(HttpResponseMessage resp, string endpoint)
        {
            if (resp.IsSuccessStatusCode) return;
            string body = resp.Content != null
                ? resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                : "";
            throw Build(resp, endpoint, body);
        }

        public static async Task ThrowIfErrorAsync(HttpResponseMessage resp, string endpoint)
        {
            if (resp.IsSuccessStatusCode) return;
            string body = resp.Content != null ? await resp.Content.ReadAsStringAsync() : "";
            throw Build(resp, endpoint, body);
        }

        public static Exception Build(HttpResponseMessage resp, string endpoint, string body)
        {
            string details = string.IsNullOrWhiteSpace(body) ? "No response body." : body.Trim();
            return new HttpRequestException(
                $"Ollama {endpoint} failed with HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}: {details}");
        }

        /// <summary>
        /// True when the response body signals that the model can't apply
        /// the <c>format</c> field (missing vocabulary), so structured-output
        /// callers should retry via the prompt-based fallback instead.
        /// </summary>
        public static bool ShouldFallbackFromStructuredFormatError(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return false;
            string value = body.ToLowerInvariant();
            return value.Contains("failed to load model vocabulary required for format")
                || (value.Contains("format") && value.Contains("vocabulary"));
        }
    }
}
