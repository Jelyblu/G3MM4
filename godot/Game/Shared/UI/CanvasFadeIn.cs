using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Fades a screen in when it loads instead of popping in at full brightness. Put it as the last,
    /// full-rect child of the screen's root Control: it fades its parent and, being on top, swallows
    /// clicks until the fade ends so a stray click can't land mid-transition (Unity's CanvasGroup
    /// blocksRaycasts, which Godot has no equivalent of).
    /// </summary>
    [GlobalClass]
    public partial class CanvasFadeIn : Control
    {
        [Export] public float Duration { get; set; } = 0.6f;

        private CanvasItem _target;
        private float _elapsed;
        private UnscaledClock _clock;

        public override void _Ready()
        {
            _target = GetParent() as CanvasItem;
            MouseFilter = MouseFilterEnum.Stop;
            // A paused tree must not freeze the fade (Unity used unscaled time).
            ProcessMode = ProcessModeEnum.Always;
            _clock.Tick();
            SetAlpha(0f);
        }

        public override void _Process(double delta)
        {
            if (_target == null || _elapsed >= Duration) return;
            _elapsed += _clock.Tick();
            SetAlpha(UIMotionMath.FadeAlpha(_elapsed, Duration));
            if (_elapsed >= Duration) MouseFilter = MouseFilterEnum.Ignore;
        }

        private void SetAlpha(float alpha)
        {
            if (_target == null) return;
            var m = _target.Modulate;
            m.A = alpha;
            _target.Modulate = m;
        }
    }
}
