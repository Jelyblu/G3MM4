using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class TranslatableTextButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const string ButtonName = "TranslateButton";

        [SerializeField] private TranslationGameUI _translationUi;
        [SerializeField] private Vector2 _buttonSize = new Vector2(84f, 26f);

        private TextMeshProUGUI _label;
        private Button _button;
        private GameObject _buttonObject;

        public void Configure(TranslationGameUI translationUi)
        {
            _translationUi = translationUi;
            EnsureButton();
        }

        private void Awake()
        {
            _label = GetComponent<TextMeshProUGUI>();
            EnsureButton();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetButtonVisible(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetButtonVisible(false);
        }

        private void EnsureButton()
        {
            if (_label == null)
                _label = GetComponent<TextMeshProUGUI>();

            if (_button != null)
                return;

            _label.raycastTarget = true;

            Transform existing = transform.Find(ButtonName);
            if (existing != null)
            {
                _buttonObject = existing.gameObject;
                _button = _buttonObject.GetComponent<Button>();
            }
            else
            {
                CreateButton();
            }

            if (_button != null)
            {
                _button.onClick.RemoveListener(OnTranslateClicked);
                _button.onClick.AddListener(OnTranslateClicked);
            }

            SetButtonVisible(false);
        }

        private void CreateButton()
        {
            _buttonObject = new GameObject(ButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
            _buttonObject.transform.SetParent(transform, false);

            RectTransform rect = _buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = _buttonSize;
            rect.anchoredPosition = new Vector2(-4f, -4f);

            Image image = _buttonObject.GetComponent<Image>();
            image.color = new Color(0.02f, 0.16f, 0.22f, 0.95f);

            _button = _buttonObject.GetComponent<Button>();

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(_buttonObject.transform, false);

            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            TextMeshProUGUI buttonLabel = textObject.GetComponent<TextMeshProUGUI>();
            buttonLabel.text = "Traducir";
            buttonLabel.fontSize = 12f;
            buttonLabel.fontStyle = FontStyles.Bold;
            buttonLabel.alignment = TextAlignmentOptions.Center;
            buttonLabel.color = new Color(0.55f, 0.95f, 1f, 1f);
            buttonLabel.raycastTarget = false;
        }

        private void OnTranslateClicked()
        {
            if (_translationUi == null)
                _translationUi = FindFirstObjectByType<TranslationGameUI>(FindObjectsInactive.Include);

            if (_translationUi == null || _label == null)
                return;

            string sourceText = _label.GetParsedText();
            if (string.IsNullOrWhiteSpace(sourceText))
                return;

            SetButtonVisible(false);
            _translationUi.TranslateText(sourceText);
        }

        private void SetButtonVisible(bool visible)
        {
            if (_buttonObject != null)
                _buttonObject.SetActive(visible);
        }
    }
}
