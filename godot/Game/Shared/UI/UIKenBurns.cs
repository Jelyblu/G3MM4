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
        private Container _container;
        private Vector2 _basePosition;
        /// <summary>The drift last written, so a layout change can tell its position from ours.</summary>
        private Vector2 _applied;
        private bool _writing;
        private float _time;
        private UnscaledClock _clock;

        public override void _EnterTree()
        {
            _control = GetParent() as Control;
            if (_control == null) return;
            _control.VisibilityChanged += Restart;
            _control.ItemRectChanged += OnLayoutChanged;
            // A container re-fits the image when it sorts, wiping the drift: that fit is the new base.
            _container = _control.GetParent() as Container;
            if (_container != null) _container.SortChildren += OnParentSorted;
        }

        public override void _Ready()
        {
            if (_control == null) return;
            ProcessMode = ProcessModeEnum.Always;
            // Animated every rendered frame; physics interpolation would hold it to tick steps.
            _control.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            OnLayoutChanged();
            Restart();
        }

        public override void _ExitTree()
        {
            if (_control != null && IsInstanceValid(_control))
            {
                _control.VisibilityChanged -= Restart;
                _control.ItemRectChanged -= OnLayoutChanged;
            }
            if (_container != null && IsInstanceValid(_container)) _container.SortChildren -= OnParentSorted;
            _container = null;
        }

        // Unity scaled around the RectTransform pivot and offset anchoredPosition, both of which follow
        // the layout; read them again whenever the layout (not this script) moves or resizes the image.
        private void OnLayoutChanged()
        {
            if (_writing) return;
            _control.PivotOffset = _control.Size * 0.5f;
            _basePosition = _control.Position - _applied;
        }

        private void OnParentSorted()
        {
            _applied = Vector2.Zero;
            OnLayoutChanged();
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
            _writing = true;
            _control.Scale = Vector2.One * Mathf.Lerp(1f, MaxZoom, t);
            _applied = Drift * t;
            _control.Position = _basePosition + _applied;
            _writing = false;
        }
    }
}
