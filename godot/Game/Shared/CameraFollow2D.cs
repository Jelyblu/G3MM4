using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Eases the camera after a target along X, inside fixed limits. The limits are what parallax
    /// layers size themselves against, so the backdrop never runs out at the edges. Distances are
    /// pixels (Unity units x100). <see cref="OrthographicSize"/> stands in for the Unity camera's
    /// orthographic size: the view always shows 2 x size x 100 px of world vertically.
    /// </summary>
    [GlobalClass]
    public partial class CameraFollow2D : Camera2D
    {
        public const float PixelsPerUnit = 100f;

        [Export] public Node2D Target { get; set; }
        [Export] public float SmoothTime { get; set; } = 0.45f;
        /// <summary>Leftmost and rightmost camera X. Keep them close: a long pan makes the backdrop drift too far.</summary>
        [Export] public float MinX { get; set; } = -250f;
        [Export] public float MaxX { get; set; } = 100f;
        /// <summary>Half the visible height in Unity units; 0 leaves Zoom as set.</summary>
        [Export] public float OrthographicSize { get; set; } = 5f;

        private float _velocity;
        private InterpolatedX _target;

        public float Travel => Mathf.Max(0f, MaxX - MinX);

        /// <summary>Visible world size, which parallax layers cover.</summary>
        public Vector2 ViewSize => GetViewportRect().Size / Zoom;

        public CameraFollow2D()
        {
            // It eases every rendered frame itself, like Unity's LateUpdate. Set before entering the
            // tree: an interpolated Camera2D switches itself to physics-tick updates on enter.
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        }

        public override void _EnterTree() => GetViewport().SizeChanged += ApplyOrthographicSize;

        public override void _ExitTree()
        {
            var viewport = GetViewport();
            if (viewport != null) viewport.SizeChanged -= ApplyOrthographicSize;
        }

        public override void _Ready()
        {
            // Unity's LateUpdate: after the target moved this frame.
            ProcessPriority = 100;
            ApplyOrthographicSize();
            if (Target != null) SnapTo(Target.GlobalPosition.X);
        }

        public override void _Process(double delta)
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            var p = GlobalPosition;
            float goal = Mathf.Clamp(_target.Sample(Target), MinX, MaxX);
            p.X = SmoothDamp.Step(p.X, goal, ref _velocity, SmoothTime, (float)delta);
            GlobalPosition = p;
        }

        /// <summary>Jumps to <paramref name="x"/> (clamped) with no easing, as after a teleport of the target.</summary>
        public void SnapTo(float x)
        {
            var p = GlobalPosition;
            p.X = Mathf.Clamp(x, MinX, MaxX);
            GlobalPosition = p;
            _velocity = 0f;
            _target = default;
            ResetPhysicsInterpolation();
        }

        private void ApplyOrthographicSize()
        {
            if (OrthographicSize <= 0f) return;
            float zoom = GetViewportRect().Size.Y / (2f * OrthographicSize * PixelsPerUnit);
            Zoom = new Vector2(zoom, zoom);
        }

        /// <summary>
        /// The X a physics-interpolated target is drawn at this frame. Unity's camera read the
        /// interpolated Rigidbody2D transform in LateUpdate; Godot 2D has no interpolated getter, so
        /// this keeps the last two tick positions and blends them by the interpolation fraction.
        /// </summary>
        private struct InterpolatedX
        {
            private ulong _tick;
            private float _previous;
            private float _current;
            private bool _primed;

            public float Sample(Node2D target)
            {
                float x = target.GlobalPosition.X;
                if (!target.IsPhysicsInterpolatedAndEnabled()) return x;
                ulong tick = Engine.GetPhysicsFrames();
                if (!_primed) { _previous = _current = x; _tick = tick; _primed = true; }
                else if (tick != _tick) { _previous = _current; _current = x; _tick = tick; }
                return Mathf.Lerp(_previous, _current, (float)Engine.GetPhysicsInterpolationFraction());
            }
        }
    }
}
