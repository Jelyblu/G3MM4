using UnityEngine;

namespace G3MM4.Gameplay.Player.Runtime
{
    /// <summary>
    /// Moves a 2D character to the clicked/tapped point, accepting only hits
    /// on the Ground layer. Input reading is delegated to
    /// <see cref="PointerInputReader"/>; motion + sprite flip to
    /// <see cref="ClickToMoveMotion"/>. This class keeps the Unity
    /// wiring (rigidbody, camera, animator, audio) and orchestrates them.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class ClickToMoveCharacterController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private Camera _camera;
        [SerializeField] private LayerMask _groundMask;
        [SerializeField] private bool _ignoreClicksOverUi = true;
        [Min(1f)] [SerializeField] private float _maxRayDistance = 250f;

        [Header("Movement")]
        [SerializeField] private ClickToMoveMotion.MovementMode _movementMode = ClickToMoveMotion.MovementMode.HorizontalPlatform;
        [Min(0.1f)] [SerializeField] private float _moveSpeed = 4f;
        [Min(0f)] [SerializeField] private float _stoppingDistance = 0.08f;
        [SerializeField] private bool _flipSpriteToDirection = true;

        [Header("Debug")]
        [SerializeField] private bool _drawDebugTarget = true;

        [Header("Animation")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _isMovingParameter = "IsMoving";
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Header("Footsteps")]
        [SerializeField] private AudioSource _footstepAudioSource;

        private Rigidbody2D _rigidbody;
        private ClickToMoveMotion _motion;
        private Vector2 _targetPosition;
        private bool _hasTarget;
        private bool _isMoving;
        private int _isMovingParameterHash;
        private bool _hasMovingParameter;

        public bool HasTarget => _hasTarget;
        public Vector3 TargetPosition => _targetPosition;

        private void Reset()
        {
            _camera = Camera.main;
            AssignGroundMaskIfEmpty();
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _rigidbody.freezeRotation = true;

            if (_camera == null) _camera = Camera.main;
            if (_spriteRenderer == null) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_footstepAudioSource == null) _footstepAudioSource = GetComponent<AudioSource>();

            _motion = new ClickToMoveMotion(
                _rigidbody, _spriteRenderer, _movementMode, _moveSpeed, _stoppingDistance,
                _flipSpriteToDirection);

            AssignGroundMaskIfEmpty();
            CacheAnimatorParameter();
        }

        private void Update()
        {
            TryReadDestinationInput();
            UpdateAnimator(_isMoving);
        }

        private void FixedUpdate()
        {
            _isMoving = _motion.Tick(ref _hasTarget, _targetPosition, Time.fixedDeltaTime);
            UpdateFootstepAudio(_isMoving);
        }

        private void OnDisable() => StopFootstepAudio();

        public void ClearTarget()
        {
            _hasTarget = false;
            StopFootstepAudio();
        }

        public bool TrySetTargetFromScreenPosition(Vector2 screenPosition)
        {
            if (_camera == null) return false;

            Ray ray = _camera.ScreenPointToRay(screenPosition);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray, _maxRayDistance, _groundMask);
            if (hit.collider == null || !IsGroundLayer(hit.collider.gameObject.layer))
                return false;

            _targetPosition = hit.point;
            _hasTarget = true;
            return true;
        }

        // ── Internals ────────────────────────────────────────────────────

        private void TryReadDestinationInput()
        {
            if (_ignoreClicksOverUi && PointerInputReader.IsPointerOverUi()) return;
            if (PointerInputReader.TryGetPressedScreenPosition(out Vector2 screenPosition))
                TrySetTargetFromScreenPosition(screenPosition);
        }

        private void CacheAnimatorParameter()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            _hasMovingParameter = _animator != null && !string.IsNullOrWhiteSpace(_isMovingParameter);
            _isMovingParameterHash = _hasMovingParameter ? Animator.StringToHash(_isMovingParameter) : 0;
        }

        private void UpdateAnimator(bool isMoving)
        {
            if (!_hasMovingParameter) return;
            _animator.SetBool(_isMovingParameterHash, isMoving);
        }

        private void UpdateFootstepAudio(bool isMoving)
        {
            if (_footstepAudioSource == null || _footstepAudioSource.clip == null) return;
            _footstepAudioSource.loop = true;

            if (isMoving)
            {
                if (!_footstepAudioSource.isPlaying) _footstepAudioSource.Play();
            }
            else StopFootstepAudio();
        }

        private void StopFootstepAudio()
        {
            if (_footstepAudioSource != null && _footstepAudioSource.isPlaying)
                _footstepAudioSource.Stop();
        }

        private void AssignGroundMaskIfEmpty()
        {
            if (_groundMask.value != 0) return;
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) _groundMask = 1 << groundLayer;
            else Debug.LogWarning("[ClickToMoveCharacterController] Layer 'Ground' does not exist.");
        }

        private bool IsGroundLayer(int layer) => (_groundMask.value & (1 << layer)) != 0;

        private void OnDrawGizmosSelected()
        {
            if (!_drawDebugTarget || !_hasTarget) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_targetPosition, 0.18f);
            Gizmos.DrawLine(transform.position, _targetPosition);
        }
    }
}
