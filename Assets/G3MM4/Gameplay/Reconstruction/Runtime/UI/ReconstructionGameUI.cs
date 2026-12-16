using System;
using G3MM4.Gameplay.Reconstruction.Data;
using G3MM4.Gameplay.Translation.Runtime.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Reconstruction.Runtime.UI
{
    /// <summary>
    /// "Modo Simulación" panel (GDD §5.3). The player drags English words into
    /// order; on Check the hologram line replays exactly what they built, so a
    /// wrong order shows the absurd version of the crime. Raises
    /// <see cref="ReconstructionSucceeded"/> / <see cref="ReconstructionFailed"/>
    /// for case binders.
    /// </summary>
    public class ReconstructionGameUI : MonoBehaviour
    {
        [Header("Puzzle")]
        [Tooltip("Puzzle loaded on Start when the panel is used standalone. Case binders call Open() instead.")]
        [SerializeField] private ReconstructionPuzzle _puzzle;
        [SerializeField] private bool _openOnStart;
        [Tooltip("0 = new shuffle every time. Any other value gives the same bank every time.")]
        [SerializeField] private int _shuffleSeed;

        [Header("Panel")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Key _closeKey = Key.Escape;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _instructionLabel;
        [SerializeField] private TextMeshProUGUI _simulationLabel;
        [SerializeField] private TextMeshProUGUI _verdictLabel;
        [SerializeField] private WordDropZone _answerZone;
        [SerializeField] private WordDropZone _bankZone;
        [SerializeField] private Button _checkButton;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private WordTile _wordTilePrefab;

        [Header("Tracer")]
        [SerializeField] private Slider _tracerBar;
        [SerializeField] private Color _timerSafeColor = Color.cyan;
        [SerializeField] private Color _timerDangerColor = Color.red;

        public event Action<ReconstructionPuzzle> ReconstructionSucceeded;
        public event Action<ReconstructionPuzzle> ReconstructionFailed;

        public ReconstructionPuzzle CurrentPuzzle => _puzzle;
        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private ReconstructionTileBoard _board;
        private TranslationTracerTimer _tracer;
        private int _failedChecks;
        private bool _finished;
        private bool _awaitingRetry;

        private void Awake()
        {
            _board = new ReconstructionTileBoard(_answerZone, _bankZone, _wordTilePrefab, GetComponentInParent<Canvas>());
            _tracer = new TranslationTracerTimer(_tracerBar, _timerSafeColor, _timerDangerColor);
            _tracer.TimeExpired += HandleTimeExpired;

            if (_checkButton != null) _checkButton.onClick.AddListener(Check);
            if (_retryButton != null) _retryButton.onClick.AddListener(Retry);
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);

            SetPanelVisible(false);
        }

        private void Start()
        {
            if (_openOnStart && _puzzle != null)
                Open(_puzzle);
        }

        private void Update()
        {
            if (!IsOpen) return;

            var kb = Keyboard.current;
            if (kb != null && kb[_closeKey].wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (!_finished && !_awaitingRetry)
                _tracer.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_tracer != null) _tracer.TimeExpired -= HandleTimeExpired;
            if (_checkButton != null) _checkButton.onClick.RemoveListener(Check);
            if (_retryButton != null) _retryButton.onClick.RemoveListener(Retry);
            if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
        }

        public void Open(ReconstructionPuzzle puzzle)
        {
            if (puzzle == null)
            {
                Debug.LogWarning("[ReconstructionGameUI] Open called without a puzzle.");
                return;
            }

            _puzzle = puzzle;
            SetPanelVisible(true);
            LoadPuzzle();
        }

        public void Close()
        {
            _tracer.Stop();
            SetPanelVisible(false);
        }

        public void Check()
        {
            if (_puzzle == null || _finished || _awaitingRetry) return;

            var words = _board.AnswerWords();
            ReconstructionResult result = ReconstructionEvaluator.Evaluate(
                words, _puzzle.AcceptedSentences(), _puzzle.TrapWords);

            _board.PaintAnswer(result.PositionMatches);
            SetText(_simulationLabel, ReconstructionFeedbackText.BuildSimulationLine(words));

            if (result.IsCorrect)
            {
                Finish();
                SetText(_verdictLabel, ReconstructionFeedbackText.BuildVerdict(result, _puzzle.SuccessText, -1));
                ReconstructionSucceeded?.Invoke(_puzzle);
                return;
            }

            _failedChecks++;
            int attemptsLeft = _puzzle.MaxAttempts > 0 ? Mathf.Max(0, _puzzle.MaxAttempts - _failedChecks) : -1;
            SetText(_verdictLabel, ReconstructionFeedbackText.BuildVerdict(result, _puzzle.SuccessText, attemptsLeft));

            if (attemptsLeft == 0)
            {
                Finish();
                ReconstructionFailed?.Invoke(_puzzle);
                return;
            }

            _awaitingRetry = true;
        }

        /// <summary>After a miss: unlock the tiles where they are. After the end: reshuffle and restart.</summary>
        public void Retry()
        {
            if (_puzzle == null) return;

            if (_finished)
            {
                LoadPuzzle();
                return;
            }

            _awaitingRetry = false;
            _board.Unlock();
        }

        private void LoadPuzzle()
        {
            if (!_board.IsReady)
            {
                Debug.LogError("[ReconstructionGameUI] Answer zone, word bank or tile prefab is not assigned.");
                return;
            }

            _failedChecks = 0;
            _finished = false;
            _awaitingRetry = false;

            int seed = _shuffleSeed != 0 ? _shuffleSeed : Environment.TickCount;
            _board.Fill(ReconstructionBankBuilder.Build(
                _puzzle.TargetSentence, _puzzle.TrapWords, _puzzle.KeepFirstWordCase, seed));

            SetText(_titleLabel, _puzzle.Title);
            SetText(_instructionLabel, _puzzle.Instruction);
            SetText(_simulationLabel, ReconstructionFeedbackText.BuildSimulationLine(null));
            SetText(_verdictLabel, string.Empty);

            if (_puzzle.TimeLimitSeconds > 0f) _tracer.StartCountdown(_puzzle.TimeLimitSeconds);
            else _tracer.Stop();
        }

        private void HandleTimeExpired()
        {
            if (_finished) return;
            Finish();
            SetText(_verdictLabel, ReconstructionFeedbackText.BuildTimeoutVerdict());
            ReconstructionFailed?.Invoke(_puzzle);
        }

        private void Finish()
        {
            _finished = true;
            _awaitingRetry = false;
            _tracer.Stop();
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panelRoot != null) _panelRoot.SetActive(visible);
        }

        private static void SetText(TextMeshProUGUI label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
