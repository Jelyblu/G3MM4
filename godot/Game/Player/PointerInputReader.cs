using Godot;

namespace G3MM4.Game.Player
{
    /// <summary>
    /// The pointer press that click-to-move and clickable world objects react to. Unity polled
    /// Mouse/Touchscreen every frame; here a node hands its input events in. The <see cref="PressAction"/>
    /// action is bound to the left mouse button, and touch reaches it through Godot's default
    /// touch-to-mouse emulation, so one binding covers both like the Unity version did.
    /// </summary>
    public static class PointerInputReader
    {
        public const string PressAction = "pointer_press";

        /// <summary>True when <paramref name="inputEvent"/> is a press this frame; outputs its viewport position.</summary>
        public static bool TryGetPressedScreenPosition(InputEvent inputEvent, out Vector2 screenPosition)
        {
            if (inputEvent is InputEventMouseButton mouse && inputEvent.IsActionPressed(PressAction))
            {
                screenPosition = mouse.Position;
                return true;
            }
            screenPosition = default;
            return false;
        }

        /// <summary>
        /// Unity's combined hover + click read: true for any pointer event that carries a position
        /// (motion or button), with <paramref name="wasPressed"/> set only for a press. Touch arrives as
        /// emulated mouse events, so a tap is a press at its position.
        /// </summary>
        public static bool TryGetPointerWithPress(InputEvent inputEvent, out Vector2 screenPosition, out bool wasPressed)
        {
            switch (inputEvent)
            {
                case InputEventMouseButton button:
                    screenPosition = button.Position;
                    wasPressed = inputEvent.IsActionPressed(PressAction);
                    return true;
                case InputEventMouseMotion motion:
                    screenPosition = motion.Position;
                    wasPressed = false;
                    return true;
                default:
                    screenPosition = default;
                    wasPressed = false;
                    return false;
            }
        }

        /// <summary>
        /// The pointer's last viewport position, for hover checks that must also run when only the camera
        /// moved (Unity read it every frame).
        /// </summary>
        public static Vector2 GetPointerPosition(Viewport viewport) => viewport.GetMousePosition();

        /// <summary>
        /// Unity's "is there a pointer at all": a mouse (desktop) or a finger on the screen. On a
        /// phone the last tap position lingers in Godot, so hover must not be read once it lifts.
        /// Touch reaches here as the emulated left button.
        /// </summary>
        public static bool HasPointer() =>
            !OS.HasFeature("mobile") || Input.IsMouseButtonPressed(MouseButton.Left);

        /// <summary>True when a Control that takes mouse input is under the pointer (Unity's EventSystem check).</summary>
        public static bool IsPointerOverUi(Viewport viewport) => viewport?.GuiGetHoveredControl() != null;

        /// <summary>World position under a viewport position, through the active Camera2D.</summary>
        public static Vector2 ScreenToWorld(Viewport viewport, Vector2 screenPosition) =>
            viewport.GetCanvasTransform().AffineInverse() * screenPosition;
    }
}
