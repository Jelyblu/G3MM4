using G3MM4.Gameplay.Inference.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Full-screen inspection card shown after a
    /// <see cref="CaseInterestObject2D"/> is scanned. Renders the object's
    /// preview, badge, inspection info, and streams a detective commentary
    /// from the LLM into the detective label. Streaming + typing audio
    /// delegated to <see cref="DetectiveNarratorRequest"/> and
    /// <see cref="TypingAudioLoop"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class CaseInterestInspectionUI : MonoBehaviour
    {
        [Header("Inference")]
        [SerializeField] private InferenceEngineBase _engine;

        [Header("View")]
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _photoImage;
        [SerializeField] private Image _badgeImage;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _badgeLabel;
        [SerializeField] private TextMeshProUGUI _infoLabel;
        [SerializeField] private TextMeshProUGUI _detectiveLabel;
        [SerializeField] private TextMeshProUGUI _statusLabel;
        [SerializeField] private Button _closeButton;

        [Header("Audio")]
        [SerializeField] private AudioSource _typingAudioSource;
        [SerializeField] private Vector2 _typingPitchRange = new Vector2(0.94f, 1.06f);

        [Header("State Colors")]
        [SerializeField] private Color _usefulColor = new Color(0.35f, 1f, 0.52f, 1f);
        [SerializeField] private Color _trashColor = new Color(0.85f, 0.86f, 0.88f, 1f);

        private DetectiveNarratorRequest _narrator;
        private TypingAudioLoop _typingAudio;

        private void Awake()
        {
            if (_engine == null) _engine = FindFirstObjectByType<InferenceEngineBase>();
            EnsureHelpers();
            WireCloseButton();
            Hide();
        }

        private void OnEnable() => WireCloseButton();

        private void OnDisable() => _typingAudio?.Stop();

        private void OnDestroy()
        {
            _narrator?.Cancel();
            _typingAudio?.Stop();
        }

        // ── Public ───────────────────────────────────────────────────────

        public void Show(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            if (interestObject == null || !HasRequiredReferences()) return;

            _root.SetActive(true);
            ApplyPreviewSprite(interestObject);
            ApplyLabels(interestObject, shardWasNew);

            EnsureHelpers();
            if (_engine == null) _engine = FindFirstObjectByType<InferenceEngineBase>();
            _narrator.RequestStreaming(_engine, interestObject.BuildDetectivePrompt(shardWasNew));
        }

        public void Hide()
        {
            _narrator?.Cancel();
            _typingAudio?.Stop();
            if (_root != null) _root.SetActive(false);
        }

        public void ShowDetectiveMessage(string title, string information, string detectiveComment, string status)
        {
            if (!HasRequiredReferences()) return;
            _narrator?.Cancel();
            _typingAudio?.Stop();
            _root.SetActive(true);

            _photoImage.sprite = null;
            _photoImage.enabled = false;
            _photoImage.color = Color.clear;

            _titleLabel.text = string.IsNullOrWhiteSpace(title) ? "Case Update" : title;
            _badgeImage.color = _usefulColor;
            _badgeLabel.text = "READY";
            _infoLabel.text = information ?? string.Empty;
            _detectiveLabel.text = detectiveComment ?? string.Empty;
            _statusLabel.text = status ?? string.Empty;
        }

        // ── Internals ────────────────────────────────────────────────────

        private void EnsureHelpers()
        {
            if (_typingAudio == null)
                _typingAudio = new TypingAudioLoop(_typingAudioSource, _typingPitchRange);
            if (_narrator == null)
                _narrator = new DetectiveNarratorRequest(_detectiveLabel, _typingAudio);
        }

        private void ApplyPreviewSprite(CaseInterestObject2D interestObject)
        {
            Sprite sprite = interestObject.PreviewSprite;
            _photoImage.sprite = sprite;
            _photoImage.enabled = sprite != null;
            _photoImage.color = sprite != null ? interestObject.PreviewColor : Color.clear;
            _photoImage.preserveAspect = true;
        }

        private void ApplyLabels(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            bool useful = interestObject.IsUseful;
            Color stateColor = useful ? _usefulColor : _trashColor;

            _titleLabel.text = interestObject.DisplayName;
            _badgeImage.color = stateColor;
            _badgeLabel.text = useful ? "RELEVANT" : "IRRELEVANT";
            _infoLabel.text = interestObject.BuildInspectionInfo();
            _detectiveLabel.text = string.Empty;
            _statusLabel.text = shardWasNew
                ? "Shard added to inventory"
                : useful ? "Shard already registered" : "No language shard";
        }

        private void WireCloseButton()
        {
            if (_closeButton == null) return;
            _closeButton.onClick.RemoveListener(Hide);
            _closeButton.onClick.AddListener(Hide);
        }

        private bool HasRequiredReferences()
        {
            if (_root != null && _photoImage != null && _badgeImage != null
                && _titleLabel != null && _badgeLabel != null && _infoLabel != null
                && _detectiveLabel != null && _statusLabel != null && _closeButton != null)
                return true;

            Debug.LogError(
                "[CaseInterestInspectionUI] Scene UI references are missing. " +
                "Use the CaseInterestInspectionUI prefab or wire the serialized fields.", this);
            return false;
        }
    }
}
