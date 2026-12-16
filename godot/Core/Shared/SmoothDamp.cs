using System;

namespace G3MM4.Shared
{
    /// <summary>
    /// Unity's Mathf.SmoothDamp, step for step: CameraFollow2D's easing has to land on the same
    /// curve, and Godot has no spring-damper with this exact shape.
    /// </summary>
    public static class SmoothDamp
    {
        public static float Step(float current, float target, ref float velocity, float smoothTime, float deltaTime,
            float maxSpeed = float.PositiveInfinity)
        {
            smoothTime = Math.Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime;
            float x = omega * deltaTime;
            float exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target;
            float originalTarget = target;

            float maxChange = maxSpeed * smoothTime;
            change = Math.Clamp(change, -maxChange, maxChange);
            target = current - change;

            float temp = (velocity + omega * change) * deltaTime;
            velocity = (velocity - omega * temp) * exp;
            float output = target + (change + temp) * exp;

            // Never overshoot the target.
            if (originalTarget - current > 0f == output > originalTarget)
            {
                output = originalTarget;
                velocity = deltaTime > 0f ? (output - originalTarget) / deltaTime : 0f;
            }
            return output;
        }
    }
}
