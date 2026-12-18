using System;

namespace G3MM4.Shared
{
    /// <summary>
    /// How far a panel must move up so its text field stays above the on-screen keyboard. All
    /// values are in canvas units (the 1920×1080-based coordinates the UI is laid out in).
    /// </summary>
    public static class KeyboardAvoidance
    {
        /// <summary>
        /// The lift that puts the field's bottom <paramref name="margin"/> above the keyboard, never
        /// more than the field's own top (the field must not leave the screen above) and 0 while
        /// no keyboard is up. Field edges are measured with the panel in its resting place.
        /// </summary>
        public static float Lift(float fieldTop, float fieldBottom, float keyboardTop, float keyboardHeight, float margin)
        {
            if (keyboardHeight <= 0f) return 0f;
            float needed = fieldBottom + margin - keyboardTop;
            return Math.Clamp(needed, 0f, Math.Max(0f, fieldTop));
        }

        /// <summary>
        /// The phone reports its keyboard in screen pixels; with stretch mode canvas_items the UI is
        /// drawn at <paramref name="screenScale"/> screen pixels per canvas unit.
        /// </summary>
        public static float ScreenToCanvas(float screenPixels, float screenScale) =>
            screenScale > 0f ? screenPixels / screenScale : screenPixels;
    }
}
