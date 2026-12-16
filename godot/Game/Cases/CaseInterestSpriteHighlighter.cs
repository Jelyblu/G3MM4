using G3MM4.Game.Shared.UI;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Manages the three visual states of an inspected 2D object:
    /// resting (base colours), hovered (tinted toward accent), and
    /// collected (blended toward the "found" green). The sprites under the
    /// host and their original colours come from a <see cref="SpriteTintCache"/>,
    /// so the base colour is restored exactly. Owned by
    /// <see cref="CaseInterestObject2D"/> as a plain field.
    /// </summary>
    public sealed class CaseInterestSpriteHighlighter
    {
        private readonly SpriteTintCache _cache;
        private readonly Color _hoverTint;
        private readonly float _hoverTintStrength;
        private readonly Color _collectedTint;
        private readonly float _collectedTintStrength;

        public CaseInterestSpriteHighlighter(
            Node host,
            Color hoverTint, float hoverTintStrength,
            Color collectedTint, float collectedTintStrength = 0.35f)
        {
            _cache = new SpriteTintCache(host);
            _hoverTint = hoverTint;
            _hoverTintStrength = Mathf.Clamp(hoverTintStrength, 0f, 1f);
            _collectedTint = collectedTint;
            _collectedTintStrength = Mathf.Clamp(collectedTintStrength, 0f, 1f);
        }

        /// <summary>Re-scan children for sprites and snapshot their colours.</summary>
        public void Cache() => _cache.Cache();

        public void ApplyResting() => RestoreBase();

        public void ApplyHovered() => _cache.ApplyTint(_hoverTint, _hoverTintStrength);

        public void ApplyCollected() => _cache.ApplyTint(_collectedTint, _collectedTintStrength);

        public void RestoreBase() => _cache.RestoreBase();

        public Texture2D FirstSprite => _cache.FirstSprite;

        public Color FirstColor => _cache.FirstColor;
    }
}
