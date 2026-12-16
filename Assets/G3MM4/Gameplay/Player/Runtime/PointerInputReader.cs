using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace G3MM4.Gameplay.Player.Runtime
{
    /// <summary>
    /// Cross-input-system helpers for reading a "press this frame" screen
    /// position (mouse or touch) and detecting whether the pointer sits on
    /// an EventSystem UI element. Compiles under either the new Input
    /// System or the legacy Input Manager (or both) — the branches are
    /// gated by <c>ENABLE_INPUT_SYSTEM</c> / <c>ENABLE_LEGACY_INPUT_MANAGER</c>.
    /// </summary>
    public static class PointerInputReader
    {
        /// <summary>
        /// Returns true and outputs the screen position of a "press this
        /// frame" event (left mouse button or first touch).
        /// </summary>
        public static bool TryGetPressedScreenPosition(out Vector2 screenPosition)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }

            if (Touchscreen.current != null)
            {
                foreach (var touch in Touchscreen.current.touches)
                {
                    if (touch.press.wasPressedThisFrame)
                    {
                        screenPosition = touch.position.ReadValue();
                        return true;
                    }
                }
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0))
            {
                screenPosition = Input.mousePosition;
                return true;
            }
#endif

            screenPosition = default;
            return false;
        }

        /// <summary>
        /// Returns true and outputs the current pointer screen position plus
        /// a flag indicating whether "press this frame" was true. Useful for
        /// combined hover + click detection in the same tick.
        /// </summary>
        public static bool TryGetPointerWithPress(out Vector2 screenPosition, out bool wasPressed)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                screenPosition = Mouse.current.position.ReadValue();
                wasPressed = Mouse.current.leftButton.wasPressedThisFrame;
                return true;
            }
            if (Touchscreen.current != null)
            {
                foreach (var touch in Touchscreen.current.touches)
                {
                    if (touch.press.isPressed || touch.press.wasPressedThisFrame)
                    {
                        screenPosition = touch.position.ReadValue();
                        wasPressed = touch.press.wasPressedThisFrame;
                        return true;
                    }
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.mousePresent)
            {
                screenPosition = Input.mousePosition;
                wasPressed = Input.GetMouseButtonDown(0);
                return true;
            }
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                screenPosition = touch.position;
                wasPressed = touch.phase == TouchPhase.Began;
                return true;
            }
#endif
            screenPosition = default;
            wasPressed = false;
            return false;
        }

        /// <summary>
        /// True when the active EventSystem reports that the pointer is over
        /// a UI element. Works with mouse or touch under either input backend.
        /// </summary>
        public static bool IsPointerOverUi()
        {
            if (EventSystem.current == null) return false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && EventSystem.current.IsPointerOverGameObject())
                return true;

            if (Touchscreen.current != null)
            {
                foreach (var touch in Touchscreen.current.touches)
                {
                    if (touch.press.isPressed &&
                        EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                        return true;
                }
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (EventSystem.current.IsPointerOverGameObject()) return true;
#endif

            return false;
        }
    }
}
