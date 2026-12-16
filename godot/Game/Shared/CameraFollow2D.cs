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

        public float Travel => Mathf.Max(0f, MaxX - MinX);

        /// <summary>Visible world size, which parallax layers cover.</summary>
        public Vector2 ViewSize => GetViewportRect().Size / Zoom;

        public override void _Ready()
        {
            // Unity's LateUpdate: after the target moved this frame.
            ProcessPriority = 100;
            ApplyOrthographicSize();
            GetViewport().SizeChanged += ApplyOrthographicSize;
            if (Target != null) SnapTo(Target.GlobalPosition.X);
        }

        public override void _ExitTree()
        {
            var viewport = GetViewport();
            if (viewport != null) viewport.SizeChanged -= ApplyOrthographicSize;
        }

        public override void _Process(double delta)
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            var p = Position;
            float goal = Mathf.Clamp(Target.GlobalPosition.X, MinX, MaxX);
            p.X = SmoothDamp.Step(p.X, goal, ref _velocity, SmoothTime, (float)delta);
            Position = p;
        }

        private void SnapTo(float x)
        {
            var p = Position;
            p.X = Mathf.Clamp(x, MinX, MaxX);
            Position = p;
        }

        private void ApplyOrthographicSize()
        {
            if (OrthographicSize <= 0f) return;
            float zoom = GetViewportRect().Size.Y / (2f * OrthographicSize * PixelsPerUnit);
            Zoom = new Vector2(zoom, zoom);
        }
    }
}
