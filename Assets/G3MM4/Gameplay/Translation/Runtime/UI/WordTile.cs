using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// Draggable word tile for the Translation minigame.
    /// Handles drag-and-drop between <see cref="WordDropZone"/> containers.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class WordTile : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("UI References")]
        [SerializeField] private Image _bg;
        [SerializeField] private Image _border;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("Colors")]
        [SerializeField] private Color _normalBg = new Color(0.08f, 0.10f, 0.18f, 1f);
        [SerializeField] private Color _hoverBg = new Color(0.12f, 0.16f, 0.28f, 1f);
        [SerializeField] private Color _borderCyan = new Color(0f, 1f, 0.96f, 0.6f);
        [SerializeField] private Color _correctColor = new Color(0.1f, 0.85f, 0.45f, 1f);
        [SerializeField] private Color _wrongColor = new Color(1f, 0.2f, 0.3f, 1f);

        public string Word => _label != null ? _label.text : "";

        private CanvasGroup _canvasGroup;
        private CanvasGroup CanvasGroup => _canvasGroup != null ? _canvasGroup : (_canvasGroup = GetComponent<CanvasGroup>());

        private RectTransform _rect;
        private RectTransform Rect => _rect != null ? _rect : (_rect = GetComponent<RectTransform>());

        private Canvas _rootCanvas;
        private Transform _returnParent;
        private int _returnIndex;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rect = GetComponent<RectTransform>();
        }

        /// <summary>
        /// Initializes the tile with a word and reference to the root canvas for dragging.
        /// </summary>
        public void Setup(string word, Canvas rootCanvas)
        {
            _rootCanvas = rootCanvas;
            if (_label != null) _label.text = word;
            ResetVisual();
        }

        // ── Drag handlers ──────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_rootCanvas == null) return;
            
            _returnParent = transform.parent;
            _returnIndex = transform.GetSiblingIndex();
            CanvasGroup.blocksRaycasts = false;
            CanvasGroup.alpha = 0.75f;
            transform.SetParent(_rootCanvas.transform, true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_rootCanvas == null) return;
            Rect.anchoredPosition += eventData.delta / _rootCanvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            CanvasGroup.blocksRaycasts = true;
            CanvasGroup.alpha = 1f;

            // If not dropped on a valid zone, return home
            if (transform.parent == _rootCanvas.transform)
            {
                ReturnToSaved();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_bg != null) _bg.color = _hoverBg;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_bg != null) _bg.color = _normalBg;
        }

        // ── Public helpers ─────────────────────────────────────────────

        public void AcceptDrop(Transform newParent, int siblingIndex = -1)
        {
            transform.SetParent(newParent, false);
            if (siblingIndex >= 0)
                transform.SetSiblingIndex(siblingIndex);
            
            CanvasGroup.blocksRaycasts = true;
            CanvasGroup.alpha = 1f;
        }

        public void ReturnToSaved()
        {
            transform.SetParent(_returnParent, false);
            transform.SetSiblingIndex(_returnIndex);
        }

        public void ShowResult(bool correct)
        {
            if (_border != null)
                _border.color = correct ? _correctColor : _wrongColor;
            
            CanvasGroup.blocksRaycasts = false; // Lock after check
        }

        public void ResetVisual()
        {
            if (_border != null) _border.color = _borderCyan;
            if (_bg != null) _bg.color = _normalBg;
            CanvasGroup.blocksRaycasts = true;
        }
    }
}

