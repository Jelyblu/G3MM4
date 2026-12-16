using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Translation.Runtime.UI;

namespace G3MM4.Gameplay.Translation.Runtime
{
    /// <summary>
    /// Drives the LLM through the plaintext translation-puzzle protocol with
    /// bounded retries. Emits diagnostic warnings on retry, throws on final
    /// failure. Stateless — one requester can serve many calls.
    /// </summary>
    public sealed class TranslationPuzzleRequester
    {
        private readonly IInferenceEngine _engine;
        private readonly TranslationGameUI.TopicTag _topic;
        private readonly TranslationGameUI.Difficulty _difficulty;
        private readonly int _maxAttempts;
        private readonly PromptAsset _freeGenerationOverride;
        private readonly PromptAsset _fromSourceOverride;
        private readonly TranslationDirection _direction;

        public TranslationPuzzleRequester(
            IInferenceEngine engine,
            TranslationGameUI.TopicTag topic,
            TranslationGameUI.Difficulty difficulty,
            int maxAttempts = 3,
            PromptAsset freeGenerationOverride = null,
            PromptAsset fromSourceOverride = null,
            TranslationDirection direction = TranslationDirection.EnglishToSpanish)
        {
            _direction = direction;
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _topic = topic;
            _difficulty = difficulty;
            _maxAttempts = Mathf.Max(1, maxAttempts);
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
                    Debug.LogWarning(
                        $"[TranslationPuzzleRequester] Attempt {attempt}/{_maxAttempts} failed: {lastError}");
                }
            }

            throw new FormatException(
                $"Translation model did not produce a usable puzzle after {_maxAttempts} attempts. " +
                $"Last output: {lastRaw}");
        }
    }
}
