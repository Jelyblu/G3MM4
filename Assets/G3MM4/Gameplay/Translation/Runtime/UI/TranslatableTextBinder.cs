using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    [DisallowMultipleComponent]
    public class TranslatableTextBinder : MonoBehaviour
    {
        [SerializeField] private TranslationGameUI _translationUi;
        [SerializeField] private float _scanInterval = 0.5f;
        [SerializeField] private int _minimumCharacters = 8;

        private float _nextScanTime;

        public void Configure(TranslationGameUI translationUi)
        {
            _translationUi = translationUi;
        }

        private void Update()
        {
            if (_translationUi == null)
                _translationUi = FindFirstObjectByType<TranslationGameUI>(FindObjectsInactive.Include);

            if (_translationUi == null || Time.unscaledTime < _nextScanTime)
                return;

            _nextScanTime = Time.unscaledTime + Mathf.Max(0.1f, _scanInterval);
            BindVisibleTexts();
        }

        private void BindVisibleTexts()
        {
            TextMeshProUGUI[] labels = FindObjectsByType<TextMeshProUGUI>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < labels.Length; i++)
            {
                TextMeshProUGUI label = labels[i];
                if (!CanBind(label))
                    continue;

                TranslatableTextButton button = label.GetComponent<TranslatableTextButton>();
                if (button == null)
                    button = label.gameObject.AddComponent<TranslatableTextButton>();

                button.Configure(_translationUi);
            }
        }

        private bool CanBind(TextMeshProUGUI label)
        {
            if (label == null || !label.isActiveAndEnabled)
                return false;

            if (_translationUi != null && label.transform.IsChildOf(_translationUi.transform))
                return false;

            if (label.GetComponentInParent<Button>() != null)
                return false;

            if (label.GetComponentInParent<TMP_InputField>() != null)
                return false;

            if (label.GetComponentInParent<WordTile>() != null ||
                label.GetComponentInParent<WordDropZone>() != null)
            {
                return false;
            }

            string text = label.text;
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < _minimumCharacters)
                return false;

            if (text.StartsWith("//"))
                return false;

            return true;
        }
    }
}
