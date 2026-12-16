using System;

namespace G3MM4.Shared
{
    /// <summary>
    /// Maps a Unity normalized time (0 = clip start, 1 = one full loop) onto a frame-by-frame
    /// animation with per-frame durations, as AnimatedSprite2D.SetFrameAndProgress expects.
    /// Unity's AnimatorState.cycleOffset is a normalized time, so this is how a state that
    /// enters mid-clip (G3MM4's Walk at 0.26) starts on the same sprite in Godot.
    /// </summary>
    public static class SpriteAnimationTiming
    {
        public static (int Frame, float Progress) FrameAt(float[] durations, float normalizedTime)
        {
            if (durations == null || durations.Length == 0) return (0, 0f);

            float total = 0f;
            foreach (float d in durations) total += d;
            if (total <= 0f) return (0, 0f);

            float wrapped = normalizedTime - (float)Math.Floor(normalizedTime);
            float time = wrapped * total;
            for (int i = 0; i < durations.Length; i++)
            {
                if (time < durations[i]) return (i, durations[i] > 0f ? time / durations[i] : 0f);
                time -= durations[i];
            }
            return (durations.Length - 1, 1f);
        }
    }
}
