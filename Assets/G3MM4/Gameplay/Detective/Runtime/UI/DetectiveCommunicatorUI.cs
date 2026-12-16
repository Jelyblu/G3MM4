using System.Collections;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Detective.Data;
using G3MM4.Gameplay.Inference.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Detective.Runtime.UI
{
    /// <summary>
    /// The communicator: G3MM4's only line to Marius (GDD §2). Opens the
    /// case briefing for free, then answers a limited number of questions
    /// per case. Questions are only charged when a request really starts,
    /// so an offline model or a busy engine never costs the player a hint.
    /// </summary>
    [DisallowMultipleComponent]
    public class DetectiveCommunicatorUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CaseController _caseController;
        [SerializeField] private InferenceEngineBase _engine;
        [SerializeField] private DetectiveCommunicatorConfig _config;

        [Header("View")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TextMeshProUGUI _questionLabel;
        [SerializeField] private TextMeshProUGUI _answerLabel;
        [SerializeField] private TextMeshProUGUI _hintsLabel;
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private Button _sendButton;
        [SerializeField] private Button _acknowledgeButton;
        [SerializeField] private Button[] _quickButtons = new Button[0];

        [Header("Briefing")]
        [SerializeField] private bool _autoOpenOnBriefing = true;
        [SerializeField] private bool _completeBriefingOnAcknowledge = true;

        [Header("Audio")]
        [SerializeField] private AudioSource _typingAudioSource;
        [SerializeField] private Vector2 _typingPitchRange = new Vector2(0.94f, 1.06f);

        private DetectiveHintBudget _budget;
        private DetectiveNarratorRequest _narrator;
        private TypingAudioLoop _typingAudio;
        private CaseController _bound;

        public int HintsRemaining => _budget != null ? _budget.Remaining : 0;

        private void Awake()
        {
            if (_engine == null) _engine = FindFirstObjectByType<InferenceEngineBase>();
            _budget = new DetectiveHintBudget(_config != null ? _config.HintsPerCase : 3);
            _typingAudio = new TypingAudioLoop(_typingAudioSource, _typingPitchRange);
            _narrator = new DetectiveNarratorRequest(_answerLabel, _typingAudio);
            WireButtons();
            SetWindowVisible(false);
            RefreshHints();
        }

        private IEnumerator Start()
        {
            // The case controller may live in another scene that finishes loading after us.
            while (_caseController == null)
            {
                _caseController = CaseController.Active != null
                    ? CaseController.Active
                    : FindFirstObjectByType<CaseController>();
                if (_caseController == null) yield return null;
            }
            Bind(_caseController);
        }

        private void OnDestroy()
        {
            Unbind();
            _narrator?.Cancel();
        }

        public void Open() => SetWindowVisible(true);

        public void Close() { _narrator?.Cancel(); SetWindowVisible(false); }

        /// <summary>Free summary of the case. Falls back to the case's Spanish briefing when the model is offline.</summary>
        public void OpenBriefing()
        {
            SetWindowVisible(true);
            SetAcknowledgeVisible(true);
            SetQuestion("Informe del caso");

            var ctx = DetectiveContextCollector.Collect(_caseController, _config, DetectiveQuestionKind.Free, "", HintsRemaining);
            if (!EngineReady())
            {
                string local = OfflineBriefing();
                SetAnswer(local.Length > 0 ? local : OfflineLine());
                return;
            }
            _narrator.RequestStreaming(_engine, DetectivePromptBuilder.BuildBriefing(ctx));
        }

        public void Ask(DetectiveQuestionKind kind, string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return;
            SetWindowVisible(true);

            // Busy: leave the streaming answer alone and say so in the counter line.
            if (_engine != null && _engine.IsGenerating)
            {
                if (_hintsLabel != null && _config != null) _hintsLabel.text = _config.BusyLine;
                return;
            }

            SetAcknowledgeVisible(false);
            SetQuestion(question.Trim());
            if (!EngineReady()) { SetAnswer(OfflineLine()); return; }
            if (!_budget.TryConsume()) { SetAnswer(_config != null ? _config.OutOfHintsLine : ""); RefreshHints(); return; }

            RefreshHints();
            var ctx = DetectiveContextCollector.Collect(_caseController, _config, kind, question, _budget.Remaining);
            _narrator.RequestStreaming(_engine, DetectivePromptBuilder.BuildQuestion(ctx));
        }

        private void Bind(CaseController controller)
        {
            Unbind();
            _bound = controller;
            _bound.CaseStarted += HandleCaseStarted;
            _bound.ObjectiveChanged += HandleObjectiveChanged;
            ResetBudget();
            if (_bound.State.IsStarted && !_bound.State.IsCompleted)
                HandleObjectiveChanged(_bound.State.CurrentObjective);
        }

        private void Unbind()
        {
            if (_bound == null) return;
            _bound.CaseStarted -= HandleCaseStarted;
            _bound.ObjectiveChanged -= HandleObjectiveChanged;
            _bound = null;
        }

        private void HandleCaseStarted(CaseData _) => ResetBudget();

        private void HandleObjectiveChanged(CaseObjective objective)
        {
            if (_autoOpenOnBriefing && objective.Type == CaseObjectiveType.Briefing)
                OpenBriefing();
        }

        private void Acknowledge()
        {
            SetAcknowledgeVisible(false);
            bool onBriefing = _bound != null && _bound.State.IsStarted && !_bound.State.IsCompleted
                              && _bound.State.CurrentObjective.Type == CaseObjectiveType.Briefing;
            if (_completeBriefingOnAcknowledge && onBriefing) _bound.CompleteCurrentObjective();
            Close();
        }

        private void SubmitTyped()
        {
            if (_input == null) return;
            string text = _input.text;
            _input.text = string.Empty;
            Ask(DetectiveQuestionKind.Free, text);
        }

        private void WireButtons()
        {
            if (_openButton != null) _openButton.onClick.AddListener(Open);
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
            if (_sendButton != null) _sendButton.onClick.AddListener(SubmitTyped);
            if (_acknowledgeButton != null) _acknowledgeButton.onClick.AddListener(Acknowledge);
            if (_input != null) _input.onSubmit.AddListener(_ => SubmitTyped());

            var questions = _config != null ? _config.QuickQuestions : new DetectiveQuickQuestion[0];
            for (int i = 0; i < _quickButtons.Length; i++)
            {
                var button = _quickButtons[i];
                if (button == null) continue;
                bool used = i < questions.Length;
                button.gameObject.SetActive(used);
                if (!used) continue;

                var quick = questions[i];
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = quick.Label;
                button.onClick.AddListener(() => Ask(quick.Kind, quick.Question));
            }
        }

        private void ResetBudget()
        {
            _budget.Reset(_config != null ? _config.HintsPerCase : 3);
            RefreshHints();
        }

        private bool EngineReady() =>
            _engine != null && _engine.State == ModelLoadState.Ready && !_engine.IsGenerating;

        private string OfflineBriefing()
        {
            var caseData = _caseController != null ? _caseController.CaseData : null;
            return caseData != null ? caseData.BriefingForCommunicator.Trim() : string.Empty;
        }

        private string OfflineLine() => _config != null ? _config.OfflineLine : "";

        private void RefreshHints()
        {
            if (_hintsLabel != null && _budget != null)
                _hintsLabel.text = $"Consultas: {_budget.Remaining}/{_budget.Capacity}";
        }

        private void SetWindowVisible(bool visible) { if (_window != null) _window.SetActive(visible); }

        private void SetAcknowledgeVisible(bool visible)
        {
            if (_acknowledgeButton != null) _acknowledgeButton.gameObject.SetActive(visible);
        }

        private void SetQuestion(string text) { if (_questionLabel != null) _questionLabel.text = text; }

        private void SetAnswer(string text)
        {
            _narrator?.Cancel();
            if (_answerLabel != null) _answerLabel.text = text;
        }
    }
}
