using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Chat.Runtime
{
    public enum ChatRole { User, Bot }

    /// <summary>
    /// Minimal mobile-friendly chat UI built with uGUI.
    /// Creates its own Canvas + layout at runtime so no prefab setup is needed.
    /// </summary>
    public class GemmaChatUI : MonoBehaviour
    {
        // ── Events ─────────────────────────────────────────────────────

        /// <summary>Fired when the user submits a message.</summary>
        public event Action<string> OnUserSubmit;

        /// <summary>Fired when the user taps the stop button during generation.</summary>
        public event Action OnStopRequested;

        // ── Config ─────────────────────────────────────────────────────

        [Header("Colors")]
        [SerializeField] private Color _userBubbleColor   = new Color(0.20f, 0.60f, 0.86f, 1f);
        [SerializeField] private Color _botBubbleColor    = new Color(0.22f, 0.22f, 0.24f, 1f);
        [SerializeField] private Color _textColor         = Color.white;
        [SerializeField] private Color _bgColor           = new Color(0.12f, 0.12f, 0.14f, 1f);

        [Header("Layout")]
        [SerializeField] private int _fontSize = 28;
        [SerializeField] private float _bubblePadding = 16f;
        [SerializeField] private float _inputHeight = 100f;

        // ── Runtime UI refs ────────────────────────────────────────────

        private Canvas _canvas;
        private RectTransform _scrollContent;
        private ScrollRect _scrollRect;
        private InputField _inputField;
        private Button _sendButton;
        private Button _stopButton;
        private Text _statusLabel;

        private readonly List<MessageEntry> _messages = new List<MessageEntry>();

        // ── Build UI at runtime ────────────────────────────────────────

        private void Awake()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            // ── Canvas ─────────────────────────────────────────────
            var canvasGo = new GameObject("GemmaChatCanvas");
            canvasGo.transform.SetParent(transform);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080, 1920);
            canvasGo.AddComponent<GraphicRaycaster>();

            var root = canvasGo.GetComponent<RectTransform>();

            // ── Background ─────────────────────────────────────────
            var bgGo = CreateUIElement("Background", root);
            Stretch(bgGo);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = _bgColor;

            // ── Status bar (top) ───────────────────────────────────
            var statusGo = CreateUIElement("Status", root);
            var statusRect = statusGo.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0, 1);
            statusRect.anchorMax = new Vector2(1, 1);
            statusRect.pivot = new Vector2(0.5f, 1f);
            statusRect.sizeDelta = new Vector2(0, 60);
            var statusBg = statusGo.AddComponent<Image>();
            statusBg.color = new Color(0, 0, 0, 0.4f);

            _statusLabel = CreateTextElement("StatusText", statusGo.GetComponent<RectTransform>(),
                "Cargando modelo...", _fontSize - 6, TextAnchor.MiddleCenter);
            Stretch(_statusLabel.gameObject);

            // ── Scroll view (messages area) ────────────────────────
            var scrollGo = CreateUIElement("ScrollView", root);
            var scrollRect = scrollGo.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(0, _inputHeight);
            scrollRect.offsetMax = new Vector2(0, -60);

            _scrollRect = scrollGo.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollGo.AddComponent<Image>().color = Color.clear; // needed for mask
            scrollGo.AddComponent<Mask>().showMaskGraphic = false;

            // Viewport
            var viewportGo = CreateUIElement("Viewport", scrollRect);
            Stretch(viewportGo);
            _scrollRect.viewport = viewportGo.GetComponent<RectTransform>();

            // Content (vertical layout)
            var contentGo = CreateUIElement("Content", viewportGo.GetComponent<RectTransform>());
            _scrollContent = contentGo.GetComponent<RectTransform>();
            _scrollContent.anchorMin = new Vector2(0, 1);
            _scrollContent.anchorMax = new Vector2(1, 1);
            _scrollContent.pivot = new Vector2(0.5f, 1f);
            _scrollContent.sizeDelta = new Vector2(0, 0);

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 12;
            vlg.padding = new RectOffset(16, 16, 12, 12);

            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect.content = _scrollContent;

            // ── Input bar (bottom) ─────────────────────────────────
            var inputBarGo = CreateUIElement("InputBar", root);
            var inputBarRect = inputBarGo.GetComponent<RectTransform>();
            inputBarRect.anchorMin = Vector2.zero;
            inputBarRect.anchorMax = new Vector2(1, 0);
            inputBarRect.pivot = new Vector2(0.5f, 0f);
            inputBarRect.sizeDelta = new Vector2(0, _inputHeight);
            inputBarGo.AddComponent<Image>().color = new Color(0.16f, 0.16f, 0.18f, 1f);

            var hlg = inputBarGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 8;
            hlg.padding = new RectOffset(12, 12, 8, 8);

            // Input field
            var inputGo = CreateUIElement("InputField", inputBarRect);
            inputGo.AddComponent<LayoutElement>().flexibleWidth = 1;
            var inputBg = inputGo.AddComponent<Image>();
            inputBg.color = new Color(0.25f, 0.25f, 0.27f, 1f);

            _inputField = inputGo.AddComponent<InputField>();
            _inputField.lineType = InputField.LineType.MultiLineNewline;

            var placeholder = CreateTextElement("Placeholder", inputGo.GetComponent<RectTransform>(),
                "Escribe un mensaje...", _fontSize, TextAnchor.MiddleLeft);
            placeholder.color = new Color(1, 1, 1, 0.35f);
            var phRect = placeholder.GetComponent<RectTransform>();
            phRect.offsetMin = new Vector2(_bubblePadding, 0);
            phRect.offsetMax = new Vector2(-_bubblePadding, 0);

            var inputText = CreateTextElement("Text", inputGo.GetComponent<RectTransform>(),
                "", _fontSize, TextAnchor.MiddleLeft);
            inputText.color = _textColor;
            inputText.supportRichText = false;
            var itRect = inputText.GetComponent<RectTransform>();
            itRect.offsetMin = new Vector2(_bubblePadding, 0);
            itRect.offsetMax = new Vector2(-_bubblePadding, 0);

            _inputField.textComponent = inputText;
            _inputField.placeholder = placeholder;

            // Send button
            _sendButton = CreateButton("Send", inputBarRect, "Enviar",
                new Color(0.20f, 0.65f, 0.45f, 1f), 120f);
            _sendButton.onClick.AddListener(OnSendClicked);

            // Stop button (hidden by default)
            _stopButton = CreateButton("Stop", inputBarRect, "Parar",
                new Color(0.80f, 0.25f, 0.25f, 1f), 120f);
            _stopButton.onClick.AddListener(OnStopClicked);
            _stopButton.gameObject.SetActive(false);
        }

        // ── Public API for GemmaChatManager ────────────────────────────

        /// <summary>Adds a message bubble and returns its index.</summary>
        public int AddMessage(ChatRole role, string text)
        {
            var entry = new MessageEntry { Role = role, Text = text };

            // Create bubble GameObject.
            var bubbleGo = CreateUIElement("Msg_" + _messages.Count, _scrollContent);
            var bubbleImg = bubbleGo.AddComponent<Image>();
            bubbleImg.color = role == ChatRole.User ? _userBubbleColor : _botBubbleColor;

            var le = bubbleGo.AddComponent<LayoutElement>();
            le.flexibleWidth = 0.8f;

            var textComp = CreateTextElement("Text", bubbleGo.GetComponent<RectTransform>(),
                text, _fontSize, TextAnchor.UpperLeft);
            textComp.color = _textColor;
            var tRect = textComp.GetComponent<RectTransform>();
            tRect.offsetMin = new Vector2(_bubblePadding, _bubblePadding);
            tRect.offsetMax = new Vector2(-_bubblePadding, -_bubblePadding);

            // Content size fitter so bubble grows with text.
            var csf = bubbleGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Padding via layout element on the text.
            var textLe = textComp.gameObject.AddComponent<LayoutElement>();
            textLe.flexibleWidth = 1;

            entry.TextComponent = textComp;
            entry.BubbleGo = bubbleGo;

            _messages.Add(entry);
            ScrollToBottom();

            return _messages.Count - 1;
        }

        /// <summary>Appends streamed text to an existing message bubble.</summary>
        public void AppendToMessage(int index, string token)
        {
            if (index < 0 || index >= _messages.Count) return;
            var entry = _messages[index];
            entry.Text += token;
            entry.TextComponent.text = entry.Text;
            ScrollToBottom();
        }

        /// <summary>Marks a message as finished (no more tokens incoming).</summary>
        public void FinishMessage(int index)
        {
            // No visual change needed for now, but could add a checkmark, etc.
            ScrollToBottom();
        }

        public void ClearMessages()
        {
            foreach (var m in _messages)
            {
                if (m.BubbleGo != null) Destroy(m.BubbleGo);
            }
            _messages.Clear();
        }

        public void SetEngineState(ModelLoadState state, bool isGenerating)
        {
            switch (state)
            {
                case ModelLoadState.Unloaded:
                    _statusLabel.text = "Modelo no cargado";
                    break;
                case ModelLoadState.Loading:
                    _statusLabel.text = "Cargando modelo...";
                    break;
                case ModelLoadState.Ready:
                    _statusLabel.text = isGenerating ? "Generando..." : "Gemma 4 lista";
                    break;
                case ModelLoadState.Failed:
                    _statusLabel.text = "Error al cargar modelo";
                    break;
            }

            _sendButton.gameObject.SetActive(!isGenerating);
            _stopButton.gameObject.SetActive(isGenerating);
            _inputField.interactable = state == ModelLoadState.Ready && !isGenerating;
        }

        // ── Internal ───────────────────────────────────────────────────

        private void OnSendClicked()
        {
            string text = _inputField.text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            _inputField.text = "";
            OnUserSubmit?.Invoke(text);
        }

        private void OnStopClicked()
        {
            OnStopRequested?.Invoke();
        }

        private void ScrollToBottom()
        {
            Canvas.ForceUpdateCanvases();
            _scrollRect.verticalNormalizedPosition = 0f;
        }

        // ── UI factory helpers ─────────────────────────────────────────

        private static GameObject CreateUIElement(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        private Text CreateTextElement(string name, RectTransform parent,
            string text, int fontSize, TextAnchor alignment)
        {
            var go = CreateUIElement(name, parent);
            Stretch(go);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.alignment = alignment;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button CreateButton(string name, RectTransform parent,
            string label, Color color, float width)
        {
            var go = CreateUIElement(name, parent);
            go.AddComponent<LayoutElement>().preferredWidth = width;
            var img = go.AddComponent<Image>();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateTextElement("Label", go.GetComponent<RectTransform>(),
                label, _fontSize, TextAnchor.MiddleCenter);
            txt.color = Color.white;
            txt.fontStyle = FontStyle.Bold;

            return btn;
        }

        private class MessageEntry
        {
            public ChatRole Role;
            public string Text;
            public Text TextComponent;
            public GameObject BubbleGo;
        }
    }
}
