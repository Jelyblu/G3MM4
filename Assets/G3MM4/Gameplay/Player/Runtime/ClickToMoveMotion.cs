using UnityEngine;

namespace G3MM4.Gameplay.Player.Runtime
{
    /// <summary>
    /// 2D motion for the click-to-move character. Two modes:
    /// <see cref="MovementMode.HorizontalPlatform"/> drives only the X
    /// velocity (Y left to physics — gravity, jumping); <see cref="MovementMode.Free2D"/>
    /// moves the rigidbody directly toward the target. Sprite flip on
    /// direction change is handled here so the calling MonoBehaviour keeps
    /// no motion state.
    /// </summary>
    public sealed class ClickToMoveMotion
    {
        public enum MovementMode { HorizontalPlatform, Free2D }

        private readonly Rigidbody2D _rigidbody;
        private readonly SpriteRenderer _spriteRenderer;
        private readonly bool _flipSpriteToDirection;
        private readonly float _moveSpeed;
        private readonly float _stoppingDistance;

        public MovementMode Mode { get; }

        public ClickToMoveMotion(
            Rigidbody2D rigidbody, SpriteRenderer spriteRenderer,
            MovementMode mode, float moveSpeed, float stoppingDistance,
            bool flipSpriteToDirection)
        {
            _rigidbody = rigidbody;
            _spriteRenderer = spriteRenderer;
            Mode = mode;
            _moveSpeed = Mathf.Max(0.1f, moveSpeed);
            _stoppingDistance = Mathf.Max(0f, stoppingDistance);
            _flipSpriteToDirection = flipSpriteToDirection;
        }

        /// <summary>
        /// Advance one physics step toward <paramref name="targetPosition"/>.
        /// Returns whether the character is still actively moving. When it
        /// stops (arrived or no target), sets <paramref name="hasTarget"/> to false.
        /// </summary>
        public bool Tick(ref bool hasTarget, Vector2 targetPosition, float deltaTime)
        {
            if (!hasTarget)
            {
                StopHorizontal();
                return false;
            }

            return Mode == MovementMode.Free2D
                ? MoveFree(ref hasTarget, targetPosition, deltaTime)
                : MoveHorizontal(ref hasTarget, targetPosition, deltaTime);
        }

        private bool MoveHorizontal(ref bool hasTarget, Vector2 targetPosition, float deltaTime)
        {
            float toTarget = targetPosition.x - _rigidbody.position.x;
            float distance = Mathf.Abs(toTarget);
            if (distance <= _stoppingDistance)
            {
                hasTarget = false;
                StopHorizontal();
                return false;
            }

            float direction = Mathf.Sign(toTarget);
            float speed = Mathf.Min(_moveSpeed, distance / deltaTime);
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = direction * speed;
            _rigidbody.linearVelocity = velocity;

            FaceDirection(direction);
            return speed > 0f;
        }

        private bool MoveFree(ref bool hasTarget, Vector2 targetPosition, float deltaTime)
        {
            Vector2 toTarget = targetPosition - _rigidbody.position;
            float distance = toTarget.magnitude;
            if (distance <= _stoppingDistance)
            {
                hasTarget = false;
                _rigidbody.linearVelocity = Vector2.zero;
                return false;
            }

            Vector2 direction = toTarget / distance;
            float step = Mathf.Min(_moveSpeed * deltaTime, distance - _stoppingDistance);
            _rigidbody.MovePosition(_rigidbody.position + direction * step);
            FaceDirection(direction.x);
            return step > 0f;
        }

        private void StopHorizontal()
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = 0f;
            _rigidbody.linearVelocity = velocity;
        }

        private void FaceDirection(float directionX)
        {
            if (!_flipSpriteToDirection || _spriteRenderer == null || Mathf.Abs(directionX) <= 0.001f)
                return;
            _spriteRenderer.flipX = directionX < 0f;
        }
    }
}
