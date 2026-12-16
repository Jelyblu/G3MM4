using System;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// Countdown "Tracer" for the Translation puzzle. Ticks per frame while
    /// active, updates the slider fill, swaps its color as the deadline
    /// approaches, and raises <see cref="TimeExpired"/> once it hits zero.
    /// Not a MonoBehaviour — owned by <see cref="TranslationGameUI"/> which
    /// calls <see cref="Tick"/> from its Update.
    /// </summary>
    public sealed class TranslationTracerTimer
    {
        private readonly Slider _bar;
        private readonly Color _safeColor;
        private readonly Color _dangerColor;
        private float _timer;
        private float _limit;
        private bool _isActive;

        public event Action TimeExpired;

        public bool IsActive => _isActive;

        public TranslationTracerTimer(Slider bar, Color safeColor, Color dangerColor)
        {
            _bar = bar;
            _safeColor = safeColor;
            _dangerColor = dangerColor;
        }

        public void StartCountdown(float limitSeconds)
        {
            _limit = Mathf.Max(0.01f, limitSeconds);
            _timer = _limit;
            _isActive = true;
        }

        public void Stop() => _isActive = false;

        public void Tick(float deltaTime)
        {
            if (!_isActive) return;

            _timer -= deltaTime;
            float progress = Mathf.Clamp01(_timer / _limit);

            if (_bar != null)
            {
                _bar.value = progress;
                if (_bar.fillRect != null)
                {
                    var fill = _bar.fillRect.GetComponent<Image>();
                    if (fill != null)
                        fill.color = progress < 0.3f ? _dangerColor : _safeColor;
                }
            }

            if (_timer <= 0f)
            {
                _isActive = false;
                TimeExpired?.Invoke();
            }
        }
    }
}
