using System;

namespace G3MM4.Shared
{
    /// <summary>The easing curves of the Shared UI helpers (fade, hover, Ken Burns, click pitch).</summary>
    public static class UIMotionMath
    {
        /// <summary>CanvasFadeIn: smoothstep of elapsed / duration.</summary>
        public static float FadeAlpha(float elapsed, float duration)
        {
            float t = duration > 0f ? Math.Clamp(elapsed / duration, 0f, 1f) : 1f;
            return t * t * (3f - 2f * t);
        }

        /// <summary>UIHoverScale: frame-rate independent lerp factor toward the target scale.</summary>
        public static float ExponentialLerpFactor(float speed, float deltaTime) => 1f - MathF.Exp(-speed * deltaTime);

        /// <summary>UIKenBurns: 0 → 1 → 0 over one period, eased at both ends.</summary>
        public static float KenBurnsPhase(float time, float period) =>
            0.5f - 0.5f * MathF.Cos(time / period * MathF.PI * 2f);

        /// <summary>ButtonClickAudio: a pitch inside the range, in either order; equal ends give that pitch.</summary>
        public static float RandomPitch(float a, float b, Random random)
        {
            float min = Math.Min(a, b), max = Math.Max(a, b);
            if (Math.Abs(max - min) < 1e-6f) return min;
            return min + (float)random.NextDouble() * (max - min);
        }
    }
}
