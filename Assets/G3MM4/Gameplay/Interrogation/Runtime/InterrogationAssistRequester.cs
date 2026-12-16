using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Prompts.Data;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Asks the model for Easy-mode lines or a Medium-mode word bank, with a
    /// bounded retry when the output breaks the KEY=value format.
    /// </summary>
    public sealed class InterrogationAssistRequester
    {
        private readonly IInferenceEngine _engine;
        private readonly int _maxAttempts;
        private readonly PromptAsset _phrasesOverride;
        private readonly PromptAsset _wordBankOverride;

        public InterrogationAssistRequester(
            IInferenceEngine engine, int maxAttempts = 2,
            PromptAsset phrasesOverride = null, PromptAsset wordBankOverride = null)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _maxAttempts = Mathf.Max(1, maxAttempts);
            _phrasesOverride = phrasesOverride;
            _wordBankOverride = wordBankOverride;
        }

        public Task<List<InterrogationPhraseOption>> RequestPhrasesAsync(
            string npcName, string npcBio, IReadOnlyList<string> history, CancellationToken ct) =>
            Retry(attempt => InterrogationAssistPromptBuilder.BuildPhraseOptions(
                    npcName, npcBio, history, attempt, _phrasesOverride),
                InterrogationAssistParser.ParsePhrases, ct);

        public Task<List<string>> RequestWordsAsync(
            string npcName, string npcBio, IReadOnlyList<string> history, int wordCount, CancellationToken ct) =>
            Retry(attempt => InterrogationAssistPromptBuilder.BuildWordBank(
                    npcName, npcBio, history, wordCount, attempt, _wordBankOverride),
                raw => InterrogationAssistParser.ParseWords(raw, wordCount), ct);

        private async Task<T> Retry<T>(Func<int, string> buildPrompt, Func<string, T> parse, CancellationToken ct)
        {
            FormatException last = null;
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                string raw = await _engine.GenerateResponseAsync(buildPrompt(attempt), ct);
                try { return parse(raw); }
                catch (FormatException ex) { last = ex; }
            }
            throw last ?? new FormatException("Assist request produced no output.");
        }
    }
}
