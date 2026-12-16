using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime
{
    /// <summary>
    /// Eases the camera after a target along X, inside fixed limits. The limits are what
    /// parallax layers size themselves against, so the backdrop never runs out at the edges.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothTime = 0.45f;
        [Tooltip("Leftmost and rightmost camera X. Keep them close: a long pan makes the backdrop drift too far.")]
        [SerializeField] private float _minX = -2.5f;
        [SerializeField] private float _maxX = 1f;

        private float _velocity;

        public float MinX => _minX;
        public float MaxX => _maxX;
        public float Travel => Mathf.Max(0f, _maxX - _minX);

        private void Start()
        {
            if (_target != null) SnapTo(_target.position.x);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            var p = transform.position;
            float goal = Mathf.Clamp(_target.position.x, _minX, _maxX);
            p.x = Mathf.SmoothDamp(p.x, goal, ref _velocity, _smoothTime);
            transform.position = p;
        }

        private void SnapTo(float x)
        {
            var p = transform.position;
            p.x = Mathf.Clamp(x, _minX, _maxX);
            transform.position = p;
        }
    }
}
