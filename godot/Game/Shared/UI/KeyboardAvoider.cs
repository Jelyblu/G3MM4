using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Lifts <see cref="Target"/> while the on-screen keyboard would cover <see cref="Field"/>, by
    /// exactly what keeps the field <see cref="Margin"/> above it, and puts it back when the
    /// keyboard goes down or the field loses focus. Godot on the phone overlays the keyboard on the
    /// game instead of shrinking it, so without this the input sits under the keys.
    /// </summary>
    public partial class KeyboardAvoider : Node
    {
        [Export] public Control Target { get; set; }
        [Export] public Control Field { get; set; }
        [Export] public float Margin { get; set; } = 16f;
        [Export] public float AnimationSeconds { get; set; } = 0.15f;

        /// <summary>Canvas units the target is currently raised by.</summary>
        public float CurrentLift { get; private set; }

        private float _goal;
        private float _lastHeight;
        private Tween _tween;

        public override void _EnterTree()
        {
            OnScreenKeyboard.Changed += OnKeyboardChanged;
            if (Field != null)
            {
                Field.FocusEntered += OnKeyboardChanged;
                Field.FocusExited += OnKeyboardChanged;
            }
        }

        public override void _ExitTree()
        {
            OnScreenKeyboard.Changed -= OnKeyboardChanged;
            if (Field != null && IsInstanceValid(Field))
            {
                Field.FocusEntered -= OnKeyboardChanged;
                Field.FocusExited -= OnKeyboardChanged;
            }
        }

        public override void _Ready()
        {
            RequiredWire.Check(this, Target, nameof(Target));
            RequiredWire.Check(this, Field, nameof(Field));
            // The phone's keyboard has no change signal: poll it, cheaply, only there.
            SetProcess(OnScreenKeyboard.IsDeviceKeyboard);
        }

        public override void _Process(double delta)
        {
            if (Field == null || (!Field.HasFocus() && _goal == 0f)) return;
            float height = OnScreenKeyboard.Height(GetViewport());
            if (!Mathf.IsEqualApprox(height, _lastHeight)) Recompute();
        }

        // Deferred: focus moves and the keyboard's height arrive in either order within a frame.
        private void OnKeyboardChanged() => CallDeferred(MethodName.Recompute);

        private void Recompute()
        {
            if (!IsInstanceValid(this) || Target == null || Field == null || !IsInstanceValid(Field)) return;
            float height = OnScreenKeyboard.Height(GetViewport());
            _lastHeight = height;
            float goal = 0f;
            if (Field.HasFocus() && Field.IsVisibleInTree() && height > 0f)
            {
                var rect = Field.GetGlobalRect();
                float keyboardTop = GetViewport().GetVisibleRect().End.Y - height;
                goal = KeyboardAvoidance.Lift(rect.Position.Y + CurrentLift, rect.End.Y + CurrentLift, keyboardTop, height, Margin);
            }
            if (Mathf.IsEqualApprox(goal, _goal)) return;
            _goal = goal;
            _tween?.Kill();
            _tween = CreateTween();
            _tween.TweenMethod(Callable.From<float>(ApplyLift), CurrentLift, goal, AnimationSeconds)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        }

        private void ApplyLift(float lift)
        {
            if (Target == null || !IsInstanceValid(Target)) return;
            float parentScale = Target.GetParentControl()?.GetGlobalTransform().Scale.Y ?? 1f;
            float localDelta = (lift - CurrentLift) / (parentScale > 0f ? parentScale : 1f);
            Target.OffsetTop -= localDelta;
            Target.OffsetBottom -= localDelta;
            CurrentLift = lift;
        }
    }
}
