using System;
using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// The one place the game asks how much of the screen the on-screen keyboard covers, in canvas
    /// units. On a phone it is the system keyboard (DisplayServer, which has no change signal, so
    /// callers poll it while a field has focus); on the desktop it is the mobile simulator's, which
    /// reports through <see cref="ReportSimulated"/>; otherwise 0.
    /// </summary>
    public static class OnScreenKeyboard
    {
        private static float s_simulated;

        /// <summary>Raised when the simulated keyboard changes. The phone's keyboard raises nothing.</summary>
        public static event Action Changed;

        public static bool IsDeviceKeyboard => OS.HasFeature("mobile");

        public static float Height(Viewport viewport)
        {
            if (!IsDeviceKeyboard) return s_simulated;
            float scale = viewport != null ? viewport.GetScreenTransform().Scale.Y : 1f;
            return KeyboardAvoidance.ScreenToCanvas(DisplayServer.VirtualKeyboardGetHeight(), scale);
        }

        public static void ReportSimulated(float canvasHeight)
        {
            if (Mathf.IsEqualApprox(canvasHeight, s_simulated)) return;
            s_simulated = canvasHeight;
            Changed?.Invoke();
        }
    }
}
