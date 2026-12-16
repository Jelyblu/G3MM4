using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Grows the Control it is a child of slightly under the pointer and presses it in on click, so
    /// buttons answer before their action runs. Disabled buttons stay still. Scales around the
    /// control's centre, where Unity's button pivot sat.
    /// </summary>
    [GlobalClass]
    public partial class UIHoverScale : Node
    {
        [Export] public float HoverScale { get; set; } = 1.04f;
        [Export] public float PressScale { get; set; } = 0.97f;
        [Export] public float Speed { get; set; } = 16f;

        private Control _control;
        private Vector2 _baseScale = Vector2.One;
        private float _target = 1f;
        private bool _hovered;
        private UnscaledClock _clock;

        private bool Interactable => _control is not BaseButton button || !button.Disabled;

        public override void _EnterTree()
        {
            _control = GetParent() as Control;
            if (_control == null) return;
            _control.MouseEntered += OnEnter;
            _control.MouseExited += OnExit;
            _control.GuiInput += OnGuiInput;
            _control.Resized += CentrePivot;
            _control.VisibilityChanged += OnVisibilityChanged;
        }

        public override void _Ready()
        {
            if (_control == null) return;
            // Unscaled so menus still animate while gameplay is paused.
            ProcessMode = ProcessModeEnum.Always;
            // Animated every rendered frame; physics interpolation would hold it to tick steps.
            _control.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            _baseScale = _control.Scale;
            CentrePivot();
            _clock.Tick();
        }

        public override void _ExitTree()
        {
            if (_control == null || !IsInstanceValid(_control)) return;
            _control.MouseEntered -= OnEnter;
            _control.MouseExited -= OnExit;
            _control.GuiInput -= OnGuiInput;
            _control.Resized -= CentrePivot;
            _control.VisibilityChanged -= OnVisibilityChanged;
        }

        public override void _Process(double delta)
        {
            if (_control == null || !IsInstanceValid(_control)) return;
            float t = UIMotionMath.ExponentialLerpFactor(Speed, _clock.Tick());
            _control.Scale = _control.Scale.Lerp(_baseScale * _target, t);
        }

        private void OnEnter()
        {
            _hovered = true;
            if (Interactable) _target = HoverScale;
        }

        private void OnExit()
        {
            _hovered = false;
            _target = 1f;
        }

        private void OnGuiInput(InputEvent inputEvent)
        {
            if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse) return;
            if (mouse.Pressed)
            {
                if (Interactable) _target = PressScale;
            }
            else _target = _hovered && Interactable ? HoverScale : 1f;
        }

        // Unity's OnDisable: a hidden control comes back at rest.
        private void OnVisibilityChanged()
        {
            if (_control.IsVisibleInTree()) return;
            _hovered = false;
            _target = 1f;
            _control.Scale = _baseScale;
        }

        private void CentrePivot() => _control.PivotOffset = _control.Size * 0.5f;
    }
}
