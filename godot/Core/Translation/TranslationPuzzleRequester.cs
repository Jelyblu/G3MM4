using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Prompts;

namespace G3MM4.Translation
{
    /// <summary>
    /// Drives the LLM through the plaintext translation-puzzle protocol with
    /// bounded retries. Emits diagnostic warnings on retry, throws on final
    /// failure. Stateless — one requester can serve many calls.
    /// </summary>
    public sealed class TranslationPuzzleRequester
    {
        private readonly IInferenceEngine _engine;
        private readonly TranslationTopicTag _topic;
        private readonly TranslationDifficulty _difficulty;
        private readonly int _maxAttempts;
        private readonly IPromptAsset _freeGenerationOverride;
        private readonly IPromptAsset _fromSourceOverride;
        private readonly TranslationDirection _direction;

        public TranslationPuzzleRequester(
            IInferenceEngine engine,
            TranslationTopicTag topic,
            TranslationDifficulty difficulty,
            int maxAttempts = 3,
            IPromptAsset freeGenerationOverride = null,
            IPromptAsset fromSourceOverride = null,
            TranslationDirection direction = TranslationDirection.EnglishToSpanish)
        {
            _direction = direction;
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _topic = topic;
            _difficulty = difficulty;
            _maxAttempts = Math.Max(1, maxAttempts);
            _freeGenerationOverride = freeGenerationOverride;
            _fromSourceOverride = fromSourceOverride;
        }

        /// <summary>
        /// Sends the plaintext prompt, parses the response, and retries on
        /// parse failure. Pass null/empty <paramref name="sourceText"/> to let
        /// the model choose the source sentence.
        /// </summary>
        public async Task<TranslationPuzzle> RequestAsync(string sourceText, CancellationToken ct)
        {
            string lastRaw = "";
            string lastError = "";

            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();

                string prompt = string.IsNullOrWhiteSpace(sourceText)
                    ? TranslationPromptBuilder.BuildFreeGeneration(
                        _topic, _difficulty, attempt, lastError, lastRaw, _freeGenerationOverride)
                    : _direction == TranslationDirection.SpanishToEnglish
                        ? TranslationPromptBuilder.BuildFromSpanish(
                            sourceText, _topic, _difficulty, attempt, lastError, lastRaw)
                        : TranslationPromptBuilder.BuildFromSource(
                            sourceText, _topic, _difficulty, attempt, lastError, lastRaw, _fromSourceOverride);

                string raw = await _engine.GenerateResponseAsync(prompt, ct);
                lastRaw = raw ?? "";

                try
                {
                    return TranslationPuzzleTextParser.Parse(lastRaw, sourceText, _difficulty, _topic);
                }
                catch (Exception ex) when (attempt < _maxAttempts)
                {
                    lastError = ex.Message;
                    InferenceLog.Warning?.Invoke(
                        $"[TranslationPuzzleRequester] Attempt {attempt}/{_maxAttempts} failed: {lastError}");
                }
            }

            throw new FormatException(
                $"Translation model did not produce a usable puzzle after {_maxAttempts} attempts. " +
                $"Last output: {lastRaw}");
        }
    }
}
