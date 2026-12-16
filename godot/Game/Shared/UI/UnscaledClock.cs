using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Seconds between calls, ignoring Engine.TimeScale: Unity's Time.unscaledDeltaTime, so menus keep
    /// animating while gameplay is paused or slowed. The first call returns 0.
    /// </summary>
    public struct UnscaledClock
    {
        private ulong _last;

        public float Tick()
        {
            ulong now = Time.GetTicksUsec();
            float dt = _last == 0 ? 0f : (now - _last) / 1_000_000f;
            _last = now;
            return dt;
        }
    }
}
