using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime
{
    /// <summary>
    /// Moves a backdrop sprite with a fraction of the camera's motion, and makes sure it
    /// covers the view: the same scene runs at 16:9, on 20:9 phones and on ultrawide monitors,
    /// and a fixed-size backdrop left the clear colour showing at the sides.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer2D : MonoBehaviour
    {
        [Tooltip("1 = glued to the camera (infinitely far), 0 = moves with the world, below 0 = in front of the action.")]
        [SerializeField] private float _follow;
        [Tooltip("Scale the art is laid out at. It only grows past this on screens too wide for it, " +
                 "so props placed on the art stay put on ordinary screens.")]
        [SerializeField] private float _designScale = 1f;
        [SerializeField] private Camera _camera;

        private Vector3 _origin;
        private float _cameraMidX;

        private void Start()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            _origin = transform.position;
            var follow = _camera.GetComponent<CameraFollow2D>();
            // The layer is laid out for the camera at the middle of its travel.
            _cameraMidX = follow != null ? (follow.MinX + follow.MaxX) * 0.5f : _camera.transform.position.x;
            Cover(follow != null ? follow.Travel : 0f);
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            float dx = _camera.transform.position.x - _cameraMidX;
            transform.position = _origin + new Vector3(dx * _follow, 0f, 0f);
        }

        private void Cover(float travel)
        {
            var sprite = GetComponent<SpriteRenderer>().sprite;
            if (sprite == null || !_camera.orthographic) return;
            float viewH = _camera.orthographicSize * 2f;
            float viewW = viewH * _camera.aspect;
            // Relative to the view, the layer slides by (1 - follow) of the camera's travel.
            float needW = viewW + travel * Mathf.Abs(1f - _follow) + 0.2f;
            Vector2 size = sprite.rect.size / sprite.pixelsPerUnit;
            float scale = Mathf.Max(_designScale, needW / size.x, viewH / size.y);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
