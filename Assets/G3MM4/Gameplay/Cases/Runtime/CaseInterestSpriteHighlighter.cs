using System;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    /// <summary>
    /// Manages the three visual states of an inspected 2D object:
    /// resting (base colours), hovered (tinted toward accent), and
    /// collected (blended toward the "found" green). Caches the
    /// <see cref="SpriteRenderer"/> children on demand and preserves each
    /// renderer's original colour so we can restore it exactly. Owned by
    /// <see cref="CaseInterestObject2D"/> as a plain field.
    /// </summary>
    public sealed class CaseInterestSpriteHighlighter
    {
        private readonly GameObject _host;
        private readonly Color _hoverTint;
        private readonly float _hoverTintStrength;
        private readonly Color _collectedTint;
        private readonly float _collectedTintStrength;

        private SpriteRenderer[] _renderers = Array.Empty<SpriteRenderer>();
        private Color[] _baseColors = Array.Empty<Color>();

        public CaseInterestSpriteHighlighter(
            GameObject host,
            Color hoverTint, float hoverTintStrength,
            Color collectedTint, float collectedTintStrength = 0.35f)
        {
            _host = host;
            _hoverTint = hoverTint;
            _hoverTintStrength = Mathf.Clamp01(hoverTintStrength);
            _collectedTint = collectedTint;
            _collectedTintStrength = Mathf.Clamp01(collectedTintStrength);
        }

        /// <summary>Re-scan children for sprite renderers and snapshot their colours.</summary>
        public void Cache()
        {
            _renderers = _host.GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _baseColors[i] = _renderers[i].color;
        }

        public void ApplyResting() => RestoreBase();

        public void ApplyHovered()
        {
            EnsureCoherent();
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].color = Color.Lerp(_baseColors[i], _hoverTint, _hoverTintStrength);
        }

        public void ApplyCollected()
        {
            EnsureCoherent();
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].color = Color.Lerp(_baseColors[i], _collectedTint, _collectedTintStrength);
        }

        public void RestoreBase()
        {
            if (_renderers.Length != _baseColors.Length) return;
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].color = _baseColors[i];
        }

        public Sprite FirstSprite =>
            _renderers.Length > 0 && _renderers[0] != null ? _renderers[0].sprite : null;

        public Color FirstColor =>
            _renderers.Length > 0 && _renderers[0] != null ? _renderers[0].color : Color.white;

        private void EnsureCoherent()
        {
            if (_renderers.Length != _baseColors.Length) Cache();
        }
    }
}
