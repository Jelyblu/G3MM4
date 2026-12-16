using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Translation.Runtime
{
    /// <summary>
    /// Smoke test for the Translation minigame's LLM-driven content generation.
    /// Attach next to an InferenceEngineBase (OllamaEngine in the Editor).
    /// Press the trigger key to request a fresh puzzle and see the full
    /// TranslationPuzzle logged to the Console.
    /// </summary>
    [RequireComponent(typeof(InferenceEngineBase))]
    public class TranslationPuzzleTest : MonoBehaviour
    {
        [Header("Generation parameters")]
        [Tooltip("Narrative theme that drives source-text vocabulary.")]
        [SerializeField] private TopicTag _topic = TopicTag.Corporate;

        [SerializeField] private Difficulty _difficulty = Difficulty.Medium;

        [Tooltip("Optional: steer the generator towards a specific grammar focus " +
                 "(e.g. 'past simple', 'conditional', 'passive voice'). Leave empty for random.")]
        [SerializeField] private string _grammarFocus = "";

        [Header("Trigger")]
        [SerializeField] private Key _triggerKey = Key.T;

        public enum TopicTag { Corporate, Street, Technical, Medical, Military }
        public enum Difficulty { Easy, Medium, Hard }

        private IInferenceEngine _engine;
        private CancellationTokenSource _cts;

        private void Awake() => _engine = GetComponent<InferenceEngineBase>();

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[_triggerKey].wasPressedThisFrame)
                _ = GeneratePuzzle();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }

        private async Task GeneratePuzzle()
        {
            if (_engine.State != ModelLoadState.Ready)
            {
                Debug.LogWarning($"[TranslationPuzzleTest] Engine not ready (state: {_engine.State}).");
                return;
            }
            if (_engine.IsGenerating)
            {
                Debug.LogWarning("[TranslationPuzzleTest] A generation is already in progress.");
                return;
            }

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            string prompt = BuildPrompt();
            Debug.Log("[TranslationPuzzleTest] Requesting puzzle…");

            try
            {
                var puzzle = await _engine.GenerateStructuredAsync<TranslationPuzzle>(
                    prompt, TranslationPuzzle.JsonSchema, _cts.Token);

                LogPuzzle(puzzle);
            }
            catch (System.OperationCanceledException) { /* cancelled */ }
            catch (System.Exception ex)
            {
                Debug.LogError($"[TranslationPuzzleTest] Failed: {ex.Message}");
            }
        }

        private string BuildPrompt()
        {
            string topic = _topic.ToString().ToLowerInvariant();
            string difficulty = _difficulty.ToString().ToLowerInvariant();
            int wordTarget = _difficulty switch
            {
                Difficulty.Easy   => 5,
                Difficulty.Medium => 8,
                Difficulty.Hard   => 12,
                _ => 8
            };
            int distractorCount = _difficulty switch
            {
                Difficulty.Easy   => 2,
                Difficulty.Medium => 4,
                Difficulty.Hard   => 6,
                _ => 4
            };

            string grammarLine = string.IsNullOrWhiteSpace(_grammarFocus)
                ? ""
                : $"The English sentence should emphasize the grammar point: {_grammarFocus}. ";

            return
                "You generate content for a cyberpunk language-learning game where the player " +
                "intercepts English communications and translates them to Spanish for the black market.\n\n" +
                "CRITICAL FORMAT RULE: `correct_words` and `distractor_words` are arrays where each " +
                "element is a SINGLE WORD (no spaces inside any element). NEVER put a full sentence " +
                "in one element. NEVER put alternative translations. One word per slot, always.\n\n" +
                "EXAMPLE of correct output shape (do not copy the content — just the shape):\n" +
                "{\n" +
                "  \"source_text\": \"The runner hacked the server last night.\",\n" +
                "  \"correct_words\": [\"El\", \"corredor\", \"hackeó\", \"el\", \"servidor\", \"anoche.\"],\n" +
                "  \"distractor_words\": [\"corrió\", \"ayer\", \"la\", \"computadora\"],\n" +
                "  \"difficulty\": \"easy\",\n" +
                "  \"topic_tag\": \"technical\"\n" +
                "}\n\n" +
                $"Now create ONE new puzzle with topic='{topic}' and difficulty='{difficulty}'.\n" +
                $"- source_text: a single English sentence, roughly {wordTarget} words, in character with the '{topic}' theme. " +
                grammarLine +
                "Use natural, idiomatic English (not textbook English).\n" +
                "- correct_words: the Spanish translation tokenised word-by-word in reading order. " +
                "Split on spaces; keep punctuation attached to the preceding word (e.g. 'anoche.'). " +
                "Joining these tokens with single spaces must yield the fluent Spanish translation. " +
                "No element may contain spaces.\n" +
                $"- distractor_words: exactly {distractorCount} single Spanish words (no spaces each) " +
                "that look plausible in this context but do NOT appear in correct_words. Mix common " +
                "mistakes, false friends, wrong tenses, or near-synonyms. Never duplicate any word " +
                "from correct_words.\n" +
                $"- difficulty: must be exactly '{difficulty}'.\n" +
                $"- topic_tag: must be exactly '{topic}'.\n";
        }

        private void LogPuzzle(TranslationPuzzle p)
        {
            string correct = p.correct_words != null ? string.Join(" ", p.correct_words) : "(null)";
            string distractors = p.distractor_words != null ? string.Join(", ", p.distractor_words) : "(null)";

            Debug.Log(
                "[TranslationPuzzleTest] ✓ Puzzle received:\n" +
                $"  topic: {p.topic_tag}   difficulty: {p.difficulty}\n" +
                $"  EN: {p.source_text}\n" +
                $"  ES (solution): {correct}\n" +
                $"  distractors: {distractors}");
        }
    }
}
