using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    /// <summary>
    /// Faint motes of light drifting upwards across its rect: ambient life for menu screens
    /// without a camera or particle system (overlay canvases can't show particles).
    /// </summary>
    public class UIAmbientMotes : MonoBehaviour
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private int _count = 28;
        [SerializeField] private Vector2 _sizeRange = new Vector2(6f, 18f);
        [SerializeField] private Vector2 _speedRange = new Vector2(10f, 32f);
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 0.35f;
        [SerializeField] private Color[] _colors =
        {
            new Color(0.75f, 0.5f, 1f), new Color(0.45f, 0.9f, 1f), new Color(1f, 0.78f, 0.36f)
        };

        private RectTransform _area;
        private RectTransform[] _motes;
        private Image[] _images;
        private float[] _speed, _phase;

        private void Start()
        {
            _area = (RectTransform)transform;
            _motes = new RectTransform[_count];
            _images = new Image[_count];
            _speed = new float[_count];
            _phase = new float[_count];
            for (int i = 0; i < _count; i++)
            {
                var go = new GameObject("Mote", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                _motes[i] = (RectTransform)go.transform;
                _images[i] = go.GetComponent<Image>();
                _images[i].sprite = _sprite;
                _images[i].raycastTarget = false;
                Respawn(i, Random.Range(0f, 1f));
            }
        }

        private void Respawn(int i, float heightFraction)
        {
            var rect = _area.rect;
            float size = Random.Range(_sizeRange.x, _sizeRange.y);
            _motes[i].sizeDelta = new Vector2(size, size);
            _motes[i].anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax),
                Mathf.Lerp(rect.yMin, rect.yMax, heightFraction));
            _speed[i] = Random.Range(_speedRange.x, _speedRange.y);
            _phase[i] = Random.Range(0f, 10f);
            if (_colors.Length > 0) _images[i].color = _colors[Random.Range(0, _colors.Length)];
        }

        private void Update()
        {
            if (_motes == null) return;
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime, top = _area.rect.yMax;
            for (int i = 0; i < _motes.Length; i++)
            {
                var p = _motes[i].anchoredPosition;
                p.y += _speed[i] * dt;
                p.x += Mathf.Sin(now * 0.6f + _phase[i]) * 6f * dt;
                _motes[i].anchoredPosition = p;
                var c = _images[i].color;
                c.a = _maxAlpha * (0.5f + 0.5f * Mathf.Sin(now * 1.3f + _phase[i]));
                _images[i].color = c;
                if (p.y > top) Respawn(i, 0f);
            }
        }
    }
}
