using System;

namespace G3MM4.Shared
{
    /// <summary>
    /// ParallaxLayer2D's math. Units are whatever the caller uses consistently (Godot pixels in
    /// the game); <c>edgeMargin</c> is Unity's 0.2 world units of slack, 20 px at 100 px per unit.
    /// </summary>
    public static class ParallaxMath
    {
        /// <summary>Horizontal offset of a layer from its laid-out position.</summary>
        public static float Offset(float cameraX, float cameraMidX, float follow) => (cameraX - cameraMidX) * follow;

        /// <summary>
        /// Uniform scale that keeps the layer covering the view over the camera's whole travel, never
        /// below the scale the art was laid out at. Relative to the view the layer slides by
        /// (1 - follow) of the travel, so that much extra width is needed.
        /// </summary>
        public static float CoverScale(float viewWidth, float viewHeight, float cameraTravel, float follow,
            float spriteWidth, float spriteHeight, float designScale, float edgeMargin)
        {
            if (spriteWidth <= 0f || spriteHeight <= 0f) return designScale;
            float needWidth = viewWidth + cameraTravel * Math.Abs(1f - follow) + edgeMargin;
            return Math.Max(designScale, Math.Max(needWidth / spriteWidth, viewHeight / spriteHeight));
        }
    }
}
