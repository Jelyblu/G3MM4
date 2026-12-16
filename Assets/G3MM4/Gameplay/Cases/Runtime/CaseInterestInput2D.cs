using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace G3MM4.Gameplay.Cases.Runtime
{
    [DisallowMultipleComponent]
    public class CaseInterestInput2D : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private LayerMask _interestMask = ~0;
        [SerializeField] private bool _ignoreClicksOverUi = true;

        private CaseInterestObject2D[] _objects;
        private CaseInterestObject2D _hoveredObject;

        private void Awake()
        {
            if (_camera == null)
                _camera = Camera.main;

            RefreshObjects();
        }

        private void OnDisable()
        {
            SetHoveredObject(null);
        }

        private void Update()
        {
            if (_camera == null)
                _camera = Camera.main;

            if (_camera == null || !TryGetPointer(out Vector2 screenPosition, out bool wasPressed))
            {
                SetHoveredObject(null);
                return;
            }

            if (ShouldIgnorePointer())
            {
                SetHoveredObject(null);
                return;
            }

            CaseInterestObject2D hitObject = FindObjectAt(screenPosition);
            SetHoveredObject(hitObject);

            if (wasPressed && hitObject != null && !ShouldIgnoreClick())
                hitObject.Scan();
        }

        public void RefreshObjects()
        {
            _objects = FindObjectsByType<CaseInterestObject2D>(FindObjectsSortMode.None);
        }

        private CaseInterestObject2D FindObjectAt(Vector2 screenPosition)
        {
            if (_objects == null || _objects.Length == 0)
                RefreshObjects();

            Vector3 screenPoint = new Vector3(screenPosition.x, screenPosition.y, 0f);
            Vector2 worldPoint = _camera.ScreenToWorldPoint(screenPoint);

            for (int i = 0; i < _objects.Length; i++)
            {
                CaseInterestObject2D interestObject = _objects[i];
                if (interestObject == null || !interestObject.isActiveAndEnabled)
                    continue;

                if (!IsInInterestMask(interestObject.gameObject.layer))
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

            if (_hoveredObject != null)
                _hoveredObject.SetHovered(false);

            _hoveredObject = nextObject;

            if (_hoveredObject != null)
                _hoveredObject.SetHovered(true);
        }

        private bool IsInInterestMask(int layer)
        {
            return (_interestMask.value & (1 << layer)) != 0;
        }

        private bool ShouldIgnoreClick()
        {
            return ShouldIgnorePointer();
        }

        private bool ShouldIgnorePointer()
        {
            return _ignoreClicksOverUi && EventSystem.current != null &&
                   EventSystem.current.IsPointerOverGameObject();
        }

        private static bool TryGetPointer(out Vector2 screenPosition, out bool wasPressed)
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
    }
}
