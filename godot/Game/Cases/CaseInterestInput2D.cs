using System.Collections.Generic;
using G3MM4.Game.Player;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Hover and click for every <see cref="CaseInterestObject2D"/> in the scene (the members of
    /// <see cref="CaseInterestObject2D.Group"/>; seeing all of them is the design, so the scene
    /// lists none, and a new object works without rewiring): the object
    /// under the pointer is highlighted, and a press scans it. Unity polled the pointer each
    /// frame through the camera; here the hover follows the viewport's mouse position through
    /// the canvas transform and the press arrives as an unhandled input event, so a click that
    /// a Control already took never reaches the world.
    /// On a touchscreen Unity had a pointer only while a finger was down, so an object is lit only
    /// while it is touched. Godot's touch-to-mouse emulation leaves the mouse position at the last
    /// tap, so touches are tracked here and hover is dropped once the finger lifts.
    /// </summary>
    [GlobalClass]
    public partial class CaseInterestInput2D : Node
    {
        /// <summary>Physics layers whose objects can be scanned (Unity's layer mask, same bits).</summary>
        [Export(PropertyHint.Layers2DPhysics)] public uint InterestMask { get; set; } = uint.MaxValue;
        [Export] public bool IgnoreClicksOverUi { get; set; } = true;

        private List<CaseInterestObject2D> _objects;
        private List<CaseGuardInterrogationTarget2D> _guards;
        private CaseInterestObject2D _hoveredObject;
        private bool _pointerIsTouch;
        private bool _touchDown;

        public override void _Ready() => RefreshObjects();

        public override void _ExitTree() => SetHoveredObject(null);

        public override void _Process(double delta)
        {
            if ((_pointerIsTouch && !_touchDown) || ShouldIgnorePointer())
            {
                SetHoveredObject(null);
                return;
            }

            SetHoveredObject(FindObjectAt(GetViewport().GetMousePosition()));
        }

        // With IgnoreClicksOverUi a Control under the pointer takes the press before
        // _UnhandledInput, which is Unity's EventSystem check. Without it the press is read in
        // _Input so an object under UI still scans, as in Unity.
        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (IgnoreClicksOverUi) ReadPress(inputEvent);
        }

        public override void _Input(InputEvent inputEvent)
        {
            TrackPointerKind(inputEvent);
            if (!IgnoreClicksOverUi) ReadPress(inputEvent);
        }

        private void TrackPointerKind(InputEvent inputEvent)
        {
            switch (inputEvent)
            {
                case InputEventScreenTouch touch:
                    _pointerIsTouch = true;
                    _touchDown = touch.Pressed;
                    break;
                case InputEventMouse mouse when mouse.Device != InputEvent.DeviceIdEmulation:
                    _pointerIsTouch = false;
                    break;
            }
        }

        private void ReadPress(InputEvent inputEvent)
        {
            if (!PointerInputReader.TryGetPressedScreenPosition(inputEvent, out Vector2 screenPosition)) return;
            if (ShouldIgnorePointer()) return;

            CaseInterestObject2D hitObject = FindObjectAt(screenPosition);
            SetHoveredObject(hitObject);
            if (!GuardTakesPress(screenPosition)) hitObject?.Scan();
        }

        public void RefreshObjects()
        {
            _objects = SceneGroup.Members<CaseInterestObject2D>(GetTree(), CaseInterestObject2D.Group);
            _guards = SceneGroup.Members<CaseGuardInterrogationTarget2D>(GetTree(), CaseGuardInterrogationTarget2D.Group);
        }

        // Unity polled guards and objects separately, so a press on Aegis-7 over the WINE glass did
        // both in an undefined order and the card could cover the interrogation. The guard wins here.
        private bool GuardTakesPress(Vector2 screenPosition)
        {
            if (_guards == null) RefreshObjects();
            foreach (var guard in _guards)
                if (guard != null && IsInstanceValid(guard) && guard.TakesPressAt(screenPosition)) return true;
            return false;
        }

        private CaseInterestObject2D FindObjectAt(Vector2 screenPosition)
        {
            if (_objects == null || _objects.Count == 0)
                RefreshObjects();

            Vector2 worldPoint = PointerInputReader.ScreenToWorld(GetViewport(), screenPosition);

            foreach (var interestObject in _objects)
            {
                if (interestObject == null || !IsInstanceValid(interestObject)
                    || !interestObject.IsInsideTree() || !interestObject.IsVisibleInTree())
                    continue;

                if ((InterestMask & interestObject.CollisionLayer) == 0)
                    continue;

                if (interestObject.ContainsWorldPoint(worldPoint))
                    return interestObject;
            }

            return null;
        }

        private void SetHoveredObject(CaseInterestObject2D nextObject)
        {
            if (_hoveredObject == nextObject)
                return;

            if (_hoveredObject != null && IsInstanceValid(_hoveredObject))
                _hoveredObject.SetHovered(false);

            _hoveredObject = nextObject;

            if (_hoveredObject != null)
                _hoveredObject.SetHovered(true);
        }

        private bool ShouldIgnorePointer() =>
            IgnoreClicksOverUi && PointerInputReader.IsPointerOverUi(GetViewport());
    }
}
