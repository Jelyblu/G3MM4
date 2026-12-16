using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Moves a backdrop sprite with a fraction of the camera's motion, and makes sure it covers the
    /// view: the same scene runs at 16:9, on 20:9 phones and on ultrawide monitors, and a fixed-size
    /// backdrop left the clear colour showing at the sides.
    /// </summary>
    [GlobalClass]
    public partial class ParallaxLayer2D : Sprite2D
    {
        /// <summary>Unity's 0.2 world units of slack past the view edge.</summary>
        private const float EdgeMargin = 0.2f * CameraFollow2D.PixelsPerUnit;

        /// <summary>1 = glued to the camera (infinitely far), 0 = moves with the world, below 0 = in front of the action.</summary>
        [Export] public float Follow { get; set; }
        /// <summary>
        /// Scale the art is laid out at, as Unity's localScale. It only grows past this on screens too
        /// wide for it, so props placed on the art stay put on ordinary screens.
        /// </summary>
        [Export] public float DesignScale { get; set; } = 1f;
        /// <summary>The texture's Unity pixels per unit; the node scale is DesignScale x 100 / this.</summary>
        [Export] public float PixelsPerUnit { get; set; } = 100f;
        [Export] public Camera2D Camera { get; set; }

        private Vector2 _origin;
        private float _cameraMidX;
        private bool _ready;

        public override void _Ready()
        {
            ProcessPriority = 110;
            // Moved every rendered frame after the camera; tick interpolation would make it lag the camera.
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            // Deferred so the camera has applied its zoom and snapped to its target (Unity's Start order).
            CallDeferred(MethodName.Setup);
        }

        private void Setup()
        {
            Camera ??= GetViewport().GetCamera2D();
            if (Camera == null) return;
            _origin = GlobalPosition;
            var follow = Camera as CameraFollow2D;
            // The layer is laid out for the camera at the middle of its travel.
            _cameraMidX = follow != null ? (follow.MinX + follow.MaxX) * 0.5f : Camera.GlobalPosition.X;
            Cover(follow?.Travel ?? 0f);
            _ready = true;
        }

        public override void _Process(double delta)
        {
            if (!_ready || Camera == null || !IsInstanceValid(Camera)) return;
            GlobalPosition = _origin + new Vector2(ParallaxMath.Offset(Camera.GlobalPosition.X, _cameraMidX, Follow), 0f);
        }

        private void Cover(float travel)
        {
            if (Texture == null) return;
            Vector2 view = GetViewportRect().Size / Camera.Zoom;
            float unitScale = CameraFollow2D.PixelsPerUnit / PixelsPerUnit;
            Vector2 size = (RegionEnabled ? RegionRect.Size : Texture.GetSize()) * unitScale;
            float scale = ParallaxMath.CoverScale(view.X, view.Y, travel, Follow, size.X, size.Y, DesignScale, EdgeMargin);
            Scale = new Vector2(scale, scale) * unitScale;
        }
    }
}
