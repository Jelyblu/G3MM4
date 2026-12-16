using System;
using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    /// <summary>
    /// Snapshots the original colours of every <see cref="SpriteRenderer"/>
    /// under a host GameObject and lets callers apply/restore tints without
    /// losing the baseline. Used by any 2D interactable that needs a
    /// hover/collected/disabled visual state (e.g. clue objects, NPC
    /// silhouettes). Not a MonoBehaviour — owned as a plain field.
    /// </summary>
    public sealed class SpriteTintCache
    {
        private readonly GameObject _host;
        private SpriteRenderer[] _renderers = Array.Empty<SpriteRenderer>();
        private Color[] _baseColors = Array.Empty<Color>();

        public SpriteTintCache(GameObject host)
        {
            _host = host;
        }

        public void Cache()
        {
            _renderers = _host.GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _baseColors[i] = _renderers[i].color;
        }

        /// <summary>Lerp every renderer from its cached base colour toward <paramref name="tint"/>.</summary>
        public void ApplyTint(Color tint, float strength)
        {
            EnsureCoherent();
            float t = Mathf.Clamp01(strength);
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].color = Color.Lerp(_baseColors[i], tint, t);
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
