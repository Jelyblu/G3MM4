using UnityEngine;

namespace G3MM4.Gameplay.Player.Runtime
{
    /// <summary>
    /// Keeps a mirrored floor reflection in step with the character: every frame it copies the sprite and
    /// facing of the source renderer. Without it the reflection kept the first idle pose while she walked.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteReflection : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _source;

        private SpriteRenderer _reflection;

        private void Awake()
        {
            _reflection = GetComponent<SpriteRenderer>();
        }

        // LateUpdate runs after the Animator has picked this frame's sprite.
        private void LateUpdate()
        {
            if (_source == null || _reflection == null) return;
            _reflection.sprite = _source.sprite;
            _reflection.flipX = _source.flipX;
        }
    }
}
