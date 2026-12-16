using System;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Countdown "Tracer" for the Translation and Reconstruction puzzles. Ticks
    /// while active, updates the bar, swaps its fill colour as the deadline
    /// approaches, and raises <see cref="TimeExpired"/> once it hits zero.
    /// Not a node: owned by the game UI, which calls <see cref="Tick"/> from _Process.
    /// </summary>
    public sealed class TranslationTracerTimer
    {
        private readonly Godot.Range _bar;
        private readonly StyleBoxFlat _fill;
        private readonly Color _safeColor;
        private readonly Color _dangerColor;
        private float _timer;
        private float _limit;
        private bool _isActive;

        public event Action TimeExpired;

        public bool IsActive => _isActive;

        public TranslationTracerTimer(Godot.Range bar, Color safeColor, Color dangerColor)
        {
            _bar = bar;
            _safeColor = safeColor;
            _dangerColor = dangerColor;
            // The scene's fill style is shared by every instance; recolour a private copy.
            if (bar is ProgressBar progress && progress.GetThemeStylebox("fill") is StyleBoxFlat fill)
            {
                _fill = (StyleBoxFlat)fill.Duplicate();
                progress.AddThemeStyleboxOverride("fill", _fill);
            }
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
            float progress = Mathf.Clamp(_timer / _limit, 0f, 1f);

            if (_bar != null && GodotObject.IsInstanceValid(_bar))
            {
                _bar.Value = progress;
                if (_fill != null) _fill.BgColor = progress < 0.3f ? _dangerColor : _safeColor;
            }

            if (_timer <= 0f)
            {
                _isActive = false;
                TimeExpired?.Invoke();
            }
        }
    }
}
