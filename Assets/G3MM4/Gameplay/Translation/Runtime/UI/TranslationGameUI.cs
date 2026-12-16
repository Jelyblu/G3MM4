using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Translation.Runtime;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// UI controller for the Translation minigame. Delegates prompt building,
    /// LLM calls, timer ticking, answer scoring, and canvas visibility to
    /// focused helper classes under <c>Translation/Runtime/</c>.
    /// </summary>
    [RequireComponent(typeof(InferenceEngineBase))]
    public class TranslationGameUI : MonoBehaviour
    {
        [Header("Generation Settings")]
        [SerializeField] private TopicTag   _topic      = TopicTag.Corporate;
        [SerializeField] private Difficulty _difficulty = Difficulty.Medium;

        [Header("Prompt Overrides (optional)")]
        [Tooltip("PromptAsset that overrides the built-in 'free generation' template. " +
                 "Placeholders: {Topic}, {Difficulty}, {WordTarget}, {DistractorCount}, {RetryReminder}.")]
        [SerializeField] private PromptAsset _freeGenerationPromptOverride;

        [Tooltip("PromptAsset that overrides the built-in 'from source' template. " +
                 "Placeholders: {SourceText}, {Topic}, {Difficulty}, {DistractorCount}, {RetryReminder}.")]
        [SerializeField] private PromptAsset _fromSourcePromptOverride;

        [Header("Controls")]
        [SerializeField] private Key _newPuzzleKey = Key.T;
        [SerializeField] private Key _closeKey     = Key.Escape;
        [SerializeField] private bool _hideCanvasOnAwake;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _sourceLabel;
        [SerializeField] private TextMeshProUGUI _statusLabel;
        [SerializeField] private TextMeshProUGUI _resultLabel;
        [SerializeField] private TextMeshProUGUI _solutionLabel;
        [SerializeField] private WordDropZone    _answerZone;
        [SerializeField] private WordDropZone    _bankZone;
        [SerializeField] private Transform       _answerSlotsZone;
        [SerializeField] private Button          _checkBtn;
        [SerializeField] private Button          _newBtn;
        [SerializeField] private GameObject      _resultPanel;

        [Header("Prefabs")]
        [SerializeField] private WordTile   _wordTilePrefab;
        [SerializeField] private GameObject _wordSlotPrefab;

        [Header("Tracer Mechanic")]
        [SerializeField] private Slider _tracerBar;
        [SerializeField] private float  _baseTimeLimit = 30f;
        [SerializeField] private Color  _timerSafeColor   = Color.cyan;
        [SerializeField] private Color  _timerDangerColor = Color.red;

        public enum TopicTag   { Corporate, Street, Technical, Medical, Military }
        public enum Difficulty { Easy, Medium, Hard }

        private IInferenceEngine _engine;
        private Canvas _canvas;
        private TranslatableTextBinder _textBinder;
        private TranslationCanvasVisibility _visibility;
        private TranslationTracerTimer _tracer;
        private CancellationTokenSource _cts;
        private TranslationPuzzle _currentPuzzle;
        private bool _puzzleChecked;
        private TranslationDirection _direction = TranslationDirection.EnglishToSpanish;

        /// <summary>Raised after DECODE or time-out: the puzzle, its direction and whether the player got it right.</summary>
        public event Action<TranslationPuzzle, TranslationDirection, bool> PuzzleChecked;

        // ── Lifecycle ────────────────────────────────────────────────────

        private void Awake()
        {
            _engine = GetComponent<InferenceEngineBase>();
            _canvas = GetComponentInParent<Canvas>();
            _visibility = new TranslationCanvasVisibility(_canvas, gameObject);
            _visibility.RepairContentTree();

            EnsureTextBinder();

            _tracer = new TranslationTracerTimer(_tracerBar, _timerSafeColor, _timerDangerColor);
            _tracer.TimeExpired += OnTimeUp;

            if (_checkBtn != null) _checkBtn.onClick.AddListener(OnCheck);
            if (_newBtn != null)   _newBtn.onClick.AddListener(OnNewPuzzle);

            ResetUI();
            if (_hideCanvasOnAwake) SetVisible(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb[_closeKey].wasPressedThisFrame && _visibility.IsVisible)
            {
                SetVisible(false);
                return;
            }

            if (kb[_newPuzzleKey].wasPressedThisFrame && ShouldHandleNewPuzzleHotkey())
                OnNewPuzzle();

            if (!_puzzleChecked)
                _tracer.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_tracer != null) _tracer.TimeExpired -= OnTimeUp;
            if (_checkBtn != null) _checkBtn.onClick.RemoveListener(OnCheck);
            if (_newBtn != null) _newBtn.onClick.RemoveListener(OnNewPuzzle);
            _cts?.Cancel();
            _cts?.Dispose();
        }

        // ── Public entry ────────────────────────────────────────────────

        public void SetVisible(bool visible) => _visibility.SetVisible(visible);

        public void TranslateText(string sourceText) =>
            TranslateText(sourceText, TranslationDirection.EnglishToSpanish);

        public void TranslateText(string sourceText, TranslationDirection direction)
        {
            if (string.IsNullOrWhiteSpace(sourceText)) return;
            _direction = direction;
            SetVisible(true);
            _ = GeneratePuzzle(sourceText);
        }

        // ── Puzzle flow ─────────────────────────────────────────────────

        private async void OnNewPuzzle()
        {
            _direction = TranslationDirection.EnglishToSpanish;
            await GeneratePuzzle(null);
        }

        private async Task GeneratePuzzle(string sourceText)
        {
            SetVisible(true);

            if (_engine.State != ModelLoadState.Ready)
            {
                SetStatus($"Engine not ready ({_engine.State})", Color.yellow);
                return;
            }
            if (_engine.IsGenerating)
            {
                SetStatus("Generation in progress...", Color.yellow);
                return;
            }

            _puzzleChecked = false;
            if (_resultPanel != null) _resultPanel.SetActive(false);
            if (_checkBtn != null)    _checkBtn.interactable = false;
            _answerZone?.Clear();
            _bankZone?.Clear();
            if (_sourceLabel != null) _sourceLabel.text = "...";
            SetStatus("Decrypting intercepted transmission...", Color.cyan);

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            try
            {
                var requester = new TranslationPuzzleRequester(
                    _engine, _topic, _difficulty, maxAttempts: 3,
                    freeGenerationOverride: _freeGenerationPromptOverride,
                    fromSourceOverride: _fromSourcePromptOverride,
                    direction: _direction);
                _currentPuzzle = await requester.RequestAsync(sourceText, _cts.Token);
                ShowPuzzle(_currentPuzzle);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                SetStatus($"Error: {ex.Message}", Color.red);
                Debug.LogError($"[TranslationGameUI] {ex.Message}");
            }
        }

        private void ShowPuzzle(TranslationPuzzle puzzle)
        {
            if (puzzle == null) return;
            if (_sourceLabel != null) _sourceLabel.text = puzzle.source_text ?? "???";
            SetStatus("Assemble the translation before trace complete", Color.white);
            _tracer.StartCountdown(GetTimeLimit());

            PopulateAnswerSlots(puzzle);
            PopulateWordBank(puzzle);
            if (_checkBtn != null) _checkBtn.interactable = true;
        }

        private void PopulateAnswerSlots(TranslationPuzzle puzzle)
        {
            if (_answerSlotsZone == null || _wordSlotPrefab == null || puzzle.correct_words == null)
                return;

            foreach (Transform child in _answerSlotsZone)
                Destroy(child.gameObject);

            for (int i = 0; i < puzzle.correct_words.Length; i++)
            {
                var slot = Instantiate(_wordSlotPrefab, _answerSlotsZone);
                slot.SetActive(true);
            }
        }

        private void PopulateWordBank(TranslationPuzzle puzzle)
        {
            if (_bankZone == null) return;
            if (_wordTilePrefab == null)
            {
                Debug.LogWarning("[TranslationGameUI] WordTile prefab is missing!");
                return;
            }

            var allWords = new List<string>();
            if (puzzle.correct_words != null)    allWords.AddRange(puzzle.correct_words);
            if (puzzle.distractor_words != null) allWords.AddRange(puzzle.distractor_words);
            Shuffle(allWords);

            var bankRect = _bankZone.GetComponent<RectTransform>();
            foreach (var word in allWords)
            {
                var tile = Instantiate(_wordTilePrefab, bankRect);
                tile.gameObject.SetActive(true);
                tile.Setup(word, _canvas);
            }
        }

        private float GetTimeLimit() => _difficulty switch
        {
            Difficulty.Easy   => _baseTimeLimit * 1.5f,
            Difficulty.Medium => _baseTimeLimit,
            Difficulty.Hard   => _baseTimeLimit * 0.7f,
            _ => _baseTimeLimit
        };

        // ── Result flow ─────────────────────────────────────────────────

        private void OnCheck()
        {
            if (_currentPuzzle?.correct_words == null || _puzzleChecked) return;
            _puzzleChecked = true;
            _tracer.Stop();

            bool allCorrect = TranslationAnswerEvaluator.Evaluate(_currentPuzzle, _answerZone, _bankZone);
            ShowResult(allCorrect);
            if (_checkBtn != null) _checkBtn.interactable = false;
            PuzzleChecked?.Invoke(_currentPuzzle, _direction, allCorrect);
        }

        private void OnTimeUp()
        {
            _puzzleChecked = true;
            if (_checkBtn != null) _checkBtn.interactable = false;
            if (_resultPanel != null) _resultPanel.SetActive(true);
            SetResult("ENCRYPTION TRACED - FAILED", Color.red,
                      "Location compromised. Reset required.", Color.gray);
            PuzzleChecked?.Invoke(_currentPuzzle, _direction, false);
        }

        private void ShowResult(bool allCorrect)
        {
            if (_resultPanel == null) return;
            _resultPanel.SetActive(true);

            string solution = _currentPuzzle.correct_words != null
                ? string.Join(" ", _currentPuzzle.correct_words) : "";

            if (allCorrect)
                SetResult("TRANSMISSION DECODED", Color.green, "", Color.gray);
            else
                SetResult("DECRYPTION FAILED", Color.red, $"Correct: {solution}", Color.gray);
        }

        // ── Wiring helpers ──────────────────────────────────────────────

        private void EnsureTextBinder()
        {
            _textBinder = GetComponent<TranslatableTextBinder>();
            if (_textBinder == null)
                _textBinder = gameObject.AddComponent<TranslatableTextBinder>();
            _textBinder.Configure(this);
        }

        private bool ShouldHandleNewPuzzleHotkey()
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return false;
            if (!_visibility.IsCanvasActive) return false;
            return !TranslationCanvasVisibility.IsTextInputFocused();
        }

        private void ResetUI()
        {
            if (_resultPanel != null) _resultPanel.SetActive(false);
            if (_checkBtn != null)    _checkBtn.interactable = false;
            if (_sourceLabel != null) _sourceLabel.text = "READY FOR INTERCEPT";
            if (_statusLabel != null) _statusLabel.text = $"Press {_newPuzzleKey} to begin";
            if (_tracerBar != null)   _tracerBar.value = 1f;
        }

        private void SetStatus(string text, Color color)
        {
            if (_statusLabel == null) return;
            _statusLabel.text = text;
            _statusLabel.color = color;
        }

        private void SetResult(string result, Color resultColor, string solution, Color solutionColor)
        {
            if (_resultLabel != null)
            {
                _resultLabel.text = result;
                _resultLabel.color = resultColor;
            }
            if (_solutionLabel != null)
            {
                _solutionLabel.text = solution;
                _solutionLabel.color = solutionColor;
            }
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
