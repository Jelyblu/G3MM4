using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Slow push-in and drift on a still illustration, so a static cover feels like a shot. Meant for
    /// an image inside a clipping parent; it scales (around its centre) and pans the Control it is a
    /// child of. Drift is in pixels with Godot's Y down: Unity's (14, 6) upward drift is (14, -6).
    /// </summary>
    [GlobalClass]
    public partial class UIKenBurns : Node
    {
        [Export] public float MaxZoom { get; set; } = 1.07f;
        [Export] public float Period { get; set; } = 18f;
        [Export] public Vector2 Drift { get; set; } = new(14f, -6f);

        private Control _control;
        private Vector2 _basePosition;
        private float _time;
        private UnscaledClock _clock;

        public override void _Ready()
        {
            _control = GetParent() as Control;
            if (_control == null) return;
            ProcessMode = ProcessModeEnum.Always;
            _basePosition = _control.Position;
            _control.PivotOffset = _control.Size * 0.5f;
            _control.VisibilityChanged += Restart;
            Restart();
        }

        public override void _ExitTree()
        {
            if (_control != null && IsInstanceValid(_control)) _control.VisibilityChanged -= Restart;
        }

        // Unity's OnEnable: every time the image is shown the shot starts over.
        private void Restart()
        {
            _time = 0f;
            _clock = default;
            _clock.Tick();
        }

        public override void _Process(double delta)
        {
            if (_control == null || !IsInstanceValid(_control)) return;
            _time += _clock.Tick();
            float t = UIMotionMath.KenBurnsPhase(_time, Period);
            _control.Scale = Vector2.One * Mathf.Lerp(1f, MaxZoom, t);
            _control.Position = _basePosition + Drift * t;
        }
    }
}
