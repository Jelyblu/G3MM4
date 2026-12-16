using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    /// <summary>
    /// Slow push-in and drift on a still illustration, so a static cover feels like a shot.
    /// Meant for an image inside a mask; it scales and pans its own RectTransform.
    /// </summary>
    public class UIKenBurns : MonoBehaviour
    {
        [SerializeField] private float _maxZoom = 1.07f;
        [SerializeField] private float _period = 18f;
        [SerializeField] private Vector2 _drift = new Vector2(14f, 6f);

        private RectTransform _rect;
        private Vector2 _basePosition;
        private float _time;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _basePosition = _rect.anchoredPosition;
        }

        private void OnEnable() => _time = 0f;

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            // 0 → 1 → 0 over one period, eased at both ends.
            float t = 0.5f - 0.5f * Mathf.Cos(_time / _period * Mathf.PI * 2f);
            _rect.localScale = Vector3.one * Mathf.Lerp(1f, _maxZoom, t);
            _rect.anchoredPosition = _basePosition + _drift * t;
        }
    }
}
