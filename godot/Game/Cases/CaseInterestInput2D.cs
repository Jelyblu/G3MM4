using System.Collections.Generic;
using G3MM4.Game.Player;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Hover and click for every <see cref="CaseInterestObject2D"/> in the scene: the object
    /// under the pointer is highlighted, and a press scans it. Unity polled the pointer each
    /// frame through the camera; here the hover follows the viewport's mouse position through
    /// the canvas transform and the press arrives as an unhandled input event, so a click that
    /// a Control already took never reaches the world.
    /// </summary>
    [GlobalClass]
    public partial class CaseInterestInput2D : Node
    {
        /// <summary>Physics layers whose objects can be scanned (Unity's layer mask, same bits).</summary>
        [Export(PropertyHint.Layers2DPhysics)] public uint InterestMask { get; set; } = uint.MaxValue;
        [Export] public bool IgnoreClicksOverUi { get; set; } = true;

        private List<CaseInterestObject2D> _objects;
        private CaseInterestObject2D _hoveredObject;

        public override void _Ready() => RefreshObjects();

        public override void _ExitTree() => SetHoveredObject(null);

        public override void _Process(double delta)
        {
            if (ShouldIgnorePointer())
            {
                SetHoveredObject(null);
                return;
            }

            SetHoveredObject(FindObjectAt(GetViewport().GetMousePosition()));
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (!PointerInputReader.TryGetPressedScreenPosition(inputEvent, out Vector2 screenPosition)) return;
            if (ShouldIgnorePointer()) return;

            CaseInterestObject2D hitObject = FindObjectAt(screenPosition);
            SetHoveredObject(hitObject);
            hitObject?.Scan();
        }

        public void RefreshObjects()
        {
            _objects = SceneQuery.FindAll<CaseInterestObject2D>(GetTree());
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
