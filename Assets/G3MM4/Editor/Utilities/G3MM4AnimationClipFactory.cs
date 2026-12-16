using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Builds sprite-based <see cref="AnimationClip"/> assets from a
    /// numbered strip of sub-sprites in a single PNG. The generated clip
    /// binds the <c>m_Sprite</c> property of a specific child renderer
    /// (typically the "Visual" child of the G3MM4 prefab). Loops by default
    /// with the frame count and rate provided by the caller.
    /// </summary>
    public static class G3MM4AnimationClipFactory
    {
        public const string VisualChildName = "Visual";

        public static AnimationClip CreateOrUpdate(
            string clipName, string texturePath, string clipPath, float frameRate)
        {
            Sprite[] sprites = LoadSprites(texturePath);
            if (sprites.Length == 0)
                throw new InvalidOperationException($"No sprites found in {texturePath}");

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.name = clipName;
            clip.frameRate = frameRate;

            var binding = new EditorCurveBinding
            {
                path = VisualChildName,
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            var keyframes = sprites
                .Select((sprite, index) => new ObjectReferenceKeyframe
                {
                    time = index / frameRate,
                    value = sprite
                })
                .ToArray();

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.startTime = 0f;
            settings.stopTime = sprites.Length / frameRate;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Returns the first sprite bound to the visual child in
        /// <paramref name="clip"/>. Used to pick the resting frame for the
        /// prefab's <see cref="SpriteRenderer"/>.
        /// </summary>
        public static Sprite GetFirstSpriteFromClip(AnimationClip clip)
        {
            var binding = new EditorCurveBinding
            {
                path = VisualChildName,
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };
            return AnimationUtility.GetObjectReferenceCurve(clip, binding)
                ?.Select(key => key.value).OfType<Sprite>().FirstOrDefault();
        }

        // ── Internals ────────────────────────────────────────────────────

        private static Sprite[] LoadSprites(string texturePath)
        {
            return AssetDatabase.LoadAllAssetRepresentationsAtPath(texturePath)
                .OfType<Sprite>()
                .OrderBy(sprite => ExtractFrameIndex(sprite.name))
                .ToArray();
        }

        private static int ExtractFrameIndex(string spriteName)
        {
            int sep = spriteName.LastIndexOf('_');
            if (sep < 0 || sep == spriteName.Length - 1) return 0;
            return int.TryParse(spriteName.Substring(sep + 1), out int index) ? index : 0;
        }
    }
}
