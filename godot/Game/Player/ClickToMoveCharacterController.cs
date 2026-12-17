using G3MM4.Player;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Player
{
    /// <summary>
    /// Moves a 2D character to the clicked/tapped point, accepting only points on the Ground physics
    /// layer. Motion and facing come from <see cref="ClickToMoveMotion"/>; this node keeps the Godot
    /// wiring (body, animator, footsteps) and orchestrates them. Distances are pixels (Unity units x100).
    /// </summary>
    [GlobalClass]
    public partial class ClickToMoveCharacterController : RigidBody2D
    {
        /// <summary>Unity layer 8 "Ground" is Godot physics layer 9: the same bit, 256.</summary>
        public const uint DefaultGroundMask = 1u << 8;

        [ExportGroup("Input")]
        [Export(PropertyHint.Layers2DPhysics)] public uint GroundMask { get; set; } = DefaultGroundMask;
        [Export] public bool IgnoreClicksOverUi { get; set; } = true;

        [ExportGroup("Movement")]
        [Export] public MovementMode MovementMode { get; set; } = MovementMode.HorizontalPlatform;
        [Export(PropertyHint.Range, "10,2000,1,or_greater")] public float MoveSpeed { get; set; } = 400f;
        [Export(PropertyHint.Range, "0,100,0.5,or_greater")] public float StoppingDistance { get; set; } = 8f;
        [Export] public bool FlipSpriteToDirection { get; set; } = true;

        [ExportGroup("Debug")]
        [Export] public bool DrawDebugTarget { get; set; } = true;

        [ExportGroup("Animation")]
        [Export] public CharacterAnimator Animator { get; set; }
        [Export] public AnimatedSprite2D Sprite { get; set; }

        [ExportGroup("Footsteps")]
        [Export] public AudioStreamPlayer FootstepAudio { get; set; }

        private ClickToMoveMotion _motion;
        private Vector2 _targetPosition;
        private bool _hasTarget;
        private bool _isMoving;

        public bool HasTarget => _hasTarget;
        public Vector2 TargetPosition => _targetPosition;

        public override void _EnterTree()
        {
            FindMissingParts();
            if (FootstepAudio != null) FootstepAudio.Finished += OnFootstepFinished;
        }

        public override void _Ready()
        {
            LockRotation = true;
            _motion = new ClickToMoveMotion(MovementMode, MoveSpeed, StoppingDistance, FlipSpriteToDirection);
        }

        public override void _ExitTree()
        {
            StopFootstepAudio();
            if (FootstepAudio != null && IsInstanceValid(FootstepAudio)) FootstepAudio.Finished -= OnFootstepFinished;
        }

        // Clicks over UI never reach _UnhandledInput: the Control under the pointer takes them, which is
        // what Unity's EventSystem.IsPointerOverGameObject check stood for. Taps update no hover state,
        // so this is more reliable than asking the viewport what is hovered.
        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (IgnoreClicksOverUi) ReadDestination(inputEvent);
        }

        public override void _Input(InputEvent inputEvent)
        {
            if (!IgnoreClicksOverUi) ReadDestination(inputEvent);
        }

        private void ReadDestination(InputEvent inputEvent)
        {
            if (PointerInputReader.TryGetPressedScreenPosition(inputEvent, out Vector2 screenPosition))
                TrySetTargetFromScreenPosition(screenPosition);
        }

        public override void _Process(double delta)
        {
            if (Animator != null) Animator.IsMoving = _isMoving;
            if (DrawDebugTarget && GetTree().DebugCollisionsHint) QueueRedraw();
        }

        public override void _IntegrateForces(PhysicsDirectBodyState2D state)
        {
            var position = state.Transform.Origin;
            var velocity = state.LinearVelocity;
            var step = _motion.Tick(ref _hasTarget, new System.Numerics.Vector2(position.X, position.Y),
                new System.Numerics.Vector2(velocity.X, velocity.Y),
                new System.Numerics.Vector2(_targetPosition.X, _targetPosition.Y), state.Step);

            state.LinearVelocity = new Vector2(step.Velocity.X, step.Velocity.Y);
            if (step.FlipX is { } flip && Sprite != null) Sprite.FlipH = flip;
            _isMoving = step.IsMoving;
        }

        public override void _PhysicsProcess(double delta) => UpdateFootstepAudio(_isMoving);

        public void ClearTarget()
        {
            _hasTarget = false;
            StopFootstepAudio();
        }

        public bool TrySetTargetFromScreenPosition(Vector2 screenPosition)
        {
            var viewport = GetViewport();
            if (viewport == null) return false;

            var query = new PhysicsPointQueryParameters2D
            {
                Position = PointerInputReader.ScreenToWorld(viewport, screenPosition),
                CollisionMask = GroundMask,
                CollideWithAreas = true,
                CollideWithBodies = true,
            };
            // Disposed here: an undisposed result is released by a finalizer that can run after engine shutdown.
            var hits = GetWorld2D().DirectSpaceState.IntersectPoint(query, 1);
            using (var native = (Godot.Collections.Array)hits)
            {
                foreach (var hit in hits) hit.Dispose();
                if (native.Count == 0) return false;
            }

            _targetPosition = query.Position;
            _hasTarget = true;
            return true;
        }

        // ── Internals ────────────────────────────────────────────────────

        // Unity's Awake fell back to GetComponentInChildren/GetComponent for unwired fields, so a
        // character dropped in without wiring still flips, animates and makes footsteps.
        private void FindMissingParts()
        {
            Sprite ??= FindBelow<AnimatedSprite2D>(this);
            Animator ??= FindBelow<CharacterAnimator>(this);
            if (FootstepAudio == null)
                foreach (var child in NodeChildren.Of(this))
                    if (child is AudioStreamPlayer player) { FootstepAudio = player; break; }
        }

        private static T FindBelow<T>(Node root) where T : Node
        {
            foreach (var child in NodeChildren.Of(root))
            {
                if (child is T match) return match;
                var nested = FindBelow<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private void UpdateFootstepAudio(bool isMoving)
        {
            if (FootstepAudio == null || FootstepAudio.Stream == null) return;
            if (isMoving)
            {
                if (!FootstepAudio.Playing) FootstepAudio.Play();
            }
            else StopFootstepAudio();
        }

        // Unity looped the AudioSource; looping here keeps the shared mp3 import untouched.
        private void OnFootstepFinished()
        {
            if (_isMoving) FootstepAudio.Play();
        }

        private void StopFootstepAudio()
        {
            if (FootstepAudio != null && IsInstanceValid(FootstepAudio) && FootstepAudio.Playing) FootstepAudio.Stop();
        }

        public override void _Draw()
        {
            if (!DrawDebugTarget || !_hasTarget || !GetTree().DebugCollisionsHint) return;
            var local = ToLocal(_targetPosition);
            DrawArc(local, 18f, 0f, Mathf.Tau, 24, Colors.Cyan);
            DrawLine(Vector2.Zero, local, Colors.Cyan);
        }
    }
}
