using System;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Snapshots the original colours of every sprite under a host node (the host included) and lets
    /// callers apply/restore tints without losing the baseline. Used by any 2D interactable that needs
    /// a hover/collected/disabled visual state (clue objects, NPC silhouettes). Not a node: owned as a
    /// plain field. SpriteRenderer.color maps to SelfModulate, which, like it, does not reach children.
    /// </summary>
    public sealed class SpriteTintCache
    {
        private readonly Node _host;
        private CanvasItem[] _renderers = Array.Empty<CanvasItem>();
        private Color[] _baseColors = Array.Empty<Color>();

        public SpriteTintCache(Node host)
        {
            _host = host;
        }

        public void Cache()
        {
            var found = new System.Collections.Generic.List<CanvasItem>();
            Collect(_host, found);
            _renderers = found.ToArray();
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _baseColors[i] = _renderers[i].SelfModulate;
        }

        /// <summary>Lerp every sprite from its cached base colour toward <paramref name="tint"/>.</summary>
        public void ApplyTint(Color tint, float strength)
        {
            EnsureCoherent();
            float t = Mathf.Clamp(strength, 0f, 1f);
            for (int i = 0; i < _renderers.Length; i++)
                if (GodotObject.IsInstanceValid(_renderers[i])) _renderers[i].SelfModulate = _baseColors[i].Lerp(tint, t);
        }

        public void RestoreBase()
        {
            if (_renderers.Length != _baseColors.Length) return;
            for (int i = 0; i < _renderers.Length; i++)
                if (GodotObject.IsInstanceValid(_renderers[i])) _renderers[i].SelfModulate = _baseColors[i];
        }

        public Texture2D FirstSprite => _renderers.Length > 0 ? TextureOf(_renderers[0]) : null;

        public Color FirstColor =>
            _renderers.Length > 0 && GodotObject.IsInstanceValid(_renderers[0]) ? _renderers[0].SelfModulate : Colors.White;

        private void EnsureCoherent()
        {
            if (_renderers.Length != _baseColors.Length) Cache();
        }

        private static void Collect(Node node, System.Collections.Generic.List<CanvasItem> into)
        {
            if (node is Sprite2D or AnimatedSprite2D) into.Add((CanvasItem)node);
            foreach (var child in NodeChildren.Of(node)) Collect(child, into);
        }

        private static Texture2D TextureOf(CanvasItem item) => item switch
        {
            Sprite2D s when GodotObject.IsInstanceValid(s) => s.Texture,
            AnimatedSprite2D a when GodotObject.IsInstanceValid(a) && a.SpriteFrames != null =>
                a.SpriteFrames.GetFrameTexture(a.Animation, a.Frame),
            _ => null,
        };
    }
}
