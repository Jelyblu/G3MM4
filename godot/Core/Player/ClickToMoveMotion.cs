using System;
using System.Numerics;

namespace G3MM4.Player
{
    public enum MovementMode { HorizontalPlatform, Free2D }

    /// <summary>
    /// What one physics step asks of the body. <see cref="MoveTo"/> is set only in Free2D: the point the
    /// step's <see cref="Velocity"/> reaches, kept for callers and tests.
    /// </summary>
    public readonly struct MotionStep
    {
        public MotionStep(bool isMoving, Vector2 velocity, Vector2? moveTo, bool? flipX)
        {
            IsMoving = isMoving;
            Velocity = velocity;
            MoveTo = moveTo;
            FlipX = flipX;
        }

        public bool IsMoving { get; }
        public Vector2 Velocity { get; }
        public Vector2? MoveTo { get; }
        /// <summary>New sprite flip, or null to leave the sprite as it is.</summary>
        public bool? FlipX { get; }
    }

    /// <summary>
    /// 2D motion for the click-to-move character, without the engine. Two modes:
    /// <see cref="MovementMode.HorizontalPlatform"/> drives only the X velocity (Y left to physics —
    /// gravity, jumping); <see cref="MovementMode.Free2D"/> moves the body straight toward the target.
    /// Facing is decided here so the calling node keeps no motion state.
    /// </summary>
    public sealed class ClickToMoveMotion
    {
        private readonly bool _flipSpriteToDirection;
        private readonly float _moveSpeed;
        private readonly float _stoppingDistance;

        public ClickToMoveMotion(MovementMode mode, float moveSpeed, float stoppingDistance, bool flipSpriteToDirection)
        {
            Mode = mode;
            _moveSpeed = Math.Max(MinMoveSpeed, moveSpeed);
            _stoppingDistance = Math.Max(0f, stoppingDistance);
            _flipSpriteToDirection = flipSpriteToDirection;
        }

        /// <summary>Unity's floor of 0.1 units/s, in pixels.</summary>
        public const float MinMoveSpeed = 10f;

        public MovementMode Mode { get; }

        /// <summary>
        /// Advance one physics step toward <paramref name="target"/>. When the character stops
        /// (arrived or no target), sets <paramref name="hasTarget"/> to false.
        /// </summary>
        public MotionStep Tick(ref bool hasTarget, Vector2 position, Vector2 velocity, Vector2 target, float deltaTime)
        {
            if (!hasTarget) return Stopped(velocity);

            return Mode == MovementMode.Free2D
                ? MoveFree(ref hasTarget, position, velocity, target, deltaTime)
                : MoveHorizontal(ref hasTarget, position, velocity, target, deltaTime);
        }

        private MotionStep MoveHorizontal(ref bool hasTarget, Vector2 position, Vector2 velocity, Vector2 target, float deltaTime)
        {
            float toTarget = target.X - position.X;
            float distance = Math.Abs(toTarget);
            if (distance <= _stoppingDistance)
            {
                hasTarget = false;
                return Stopped(velocity);
            }

            float direction = Math.Sign(toTarget);
            float speed = Math.Min(_moveSpeed, distance / deltaTime);
            return new MotionStep(speed > 0f, new Vector2(direction * speed, velocity.Y), null, Facing(direction));
        }

        private MotionStep MoveFree(ref bool hasTarget, Vector2 position, Vector2 velocity, Vector2 target, float deltaTime)
        {
            Vector2 toTarget = target - position;
            float distance = toTarget.Length();
            if (distance <= _stoppingDistance)
            {
                hasTarget = false;
                return new MotionStep(false, Vector2.Zero, null, null);
            }

            Vector2 direction = toTarget / distance;
            float step = Math.Min(_moveSpeed * deltaTime, distance - _stoppingDistance);
            // Unity's MovePosition goes through the solver (it collides on the way); a velocity that
            // covers the step in one tick does the same, where writing the transform would tunnel.
            Vector2 stepVelocity = deltaTime > 0f ? direction * (step / deltaTime) : Vector2.Zero;
            return new MotionStep(step > 0f, stepVelocity, position + direction * step, Facing(direction.X));
        }

        private static MotionStep Stopped(Vector2 velocity) =>
            new MotionStep(false, new Vector2(0f, velocity.Y), null, null);

        private bool? Facing(float directionX)
        {
            if (!_flipSpriteToDirection || Math.Abs(directionX) <= 0.001f) return null;
            return directionX < 0f;
        }
    }
}
