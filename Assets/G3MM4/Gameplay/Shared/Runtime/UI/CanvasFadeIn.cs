using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    /// <summary>
    /// Fades a screen in when it loads instead of popping in at full brightness.
    /// Blocks input until the fade ends so a stray click can't land mid-transition.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class CanvasFadeIn : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.6f;

        private CanvasGroup _group;
        private float _elapsed;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void Update()
        {
            if (_group == null || _elapsed >= _duration) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            _group.alpha = t * t * (3f - 2f * t);
            if (t >= 1f) _group.blocksRaycasts = true;
        }
    }
}
