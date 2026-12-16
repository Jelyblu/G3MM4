using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    /// <summary>
    /// Grows a control slightly under the pointer and presses it in on click, so
    /// buttons answer before their action runs. Disabled selectables stay still.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float _hoverScale = 1.04f;
        [SerializeField] private float _pressScale = 0.97f;
        [SerializeField] private float _speed = 16f;

        private Vector3 _baseScale = Vector3.one;
        private Selectable _selectable;
        private float _target = 1f;
        private bool _hovered;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _selectable = GetComponent<Selectable>();
        }

        private void OnDisable()
        {
            _hovered = false;
            _target = 1f;
            transform.localScale = _baseScale;
        }

        private bool Interactable => _selectable == null || _selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            if (Interactable) _target = _hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _target = 1f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Interactable) _target = _pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _target = _hovered && Interactable ? _hoverScale : 1f;
        }

        private void Update()
        {
            // Unscaled so menus still animate while gameplay is paused.
            float t = 1f - Mathf.Exp(-_speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * _target, t);
        }
    }
}
