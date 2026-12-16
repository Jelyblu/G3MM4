using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Player.Runtime;
using G3MM4.Gameplay.Shared.Runtime.UI;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    /// <summary>
    /// A 2D collider that, when clicked/tapped, launches an interrogation
    /// against an NPC — gated by <see cref="CaseRelevantObjectGate"/>. Hover
    /// paints the sprites cyan when unlocked, grey when locked. Input reading
    /// is delegated to <see cref="PointerInputReader"/>; sprite tinting to
    /// <see cref="SpriteTintCache"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class CaseGuardInterrogationTarget2D : MonoBehaviour
    {
        [Header("Gate")]
        [SerializeField] private CaseRelevantObjectGate _relevantObjectGate;
        [SerializeField] private bool _requireGateUnlock = true;

        [Header("Interrogation")]
        [SerializeField] private InterrogationGameUI _interrogationUI;
        [SerializeField] private NPCProfile _npcProfile;
        [SerializeField] private CaseInterestInspectionUI _inspectionUiToClose;
        [SerializeField] private bool _closeInspectionUiOnStart = true;

        [Header("Input")]
        [SerializeField] private Camera _camera;
        [SerializeField] private bool _useExplicitPointerInput = true;
        [SerializeField] private bool _ignoreClicksOverUi = true;

        [Header("Hover")]
        [SerializeField] private Color _readyHoverTint = new Color(0.1f, 0.95f, 1f, 1f);
        [SerializeField] private Color _lockedHoverTint = new Color(0.55f, 0.55f, 0.6f, 1f);
        [Range(0f, 1f)] [SerializeField] private float _hoverTintStrength = 0.45f;

        private SpriteTintCache _tint;
        private Collider2D[] _colliders;
        private bool _isHovered;
        private int _lastStartFrame = -1;

        private void Reset()
        {
            EnsureTint().Cache();
            CacheColliders();
        }

        private void Awake()
        {
            ResolveReferences();
            EnsureTint().Cache();
            CacheColliders();
        }

        private void Update()
        {
            if (!_useExplicitPointerInput) return;

            ResolveCamera();
            if (_camera == null || !PointerInputReader.TryGetPointerWithPress(out Vector2 screen, out bool wasPressed))
            {
                SetHovered(false);
                return;
            }
            if (ShouldIgnorePointer())
            {
                SetHovered(false);
                return;
            }

            bool containsPointer = ContainsScreenPoint(screen);
            SetHovered(containsPointer);
            if (wasPressed && containsPointer) TryStartInterrogation();
        }

        private void OnDisable() => _tint?.RestoreBase();

        private void OnMouseEnter() { if (!_useExplicitPointerInput) SetHovered(true); }
        private void OnMouseExit() { if (!_useExplicitPointerInput) SetHovered(false); }
        private void OnMouseDown() { if (!_useExplicitPointerInput) TryStartInterrogation(); }

        // ── Public ───────────────────────────────────────────────────────

        public bool CanStartInterrogation()
        {
            if (!_requireGateUnlock) return true;
            ResolveReferences();
            return _relevantObjectGate != null && _relevantObjectGate.IsUnlocked;
        }

        public void StartInterrogation()
        {
            ResolveReferences();
            if (_interrogationUI == null)
            {
                Debug.LogWarning("[CaseGuardInterrogationTarget2D] Cannot find InterrogationGameUI.", this);
                return;
            }
            if (_closeInspectionUiOnStart && _inspectionUiToClose != null)
                _inspectionUiToClose.Hide();
            _interrogationUI.BeginInterrogation(_npcProfile);
        }

        // ── Internals ────────────────────────────────────────────────────

        private SpriteTintCache EnsureTint() => _tint ??= new SpriteTintCache(gameObject);

        private void ResolveReferences()
        {
            ResolveCamera();
            if (_relevantObjectGate == null)
                _relevantObjectGate = FindFirstObjectByType<CaseRelevantObjectGate>();
            if (_interrogationUI == null)
                _interrogationUI = FindFirstObjectByType<InterrogationGameUI>(FindObjectsInactive.Include);
            if (_inspectionUiToClose == null)
                _inspectionUiToClose = FindFirstObjectByType<CaseInterestInspectionUI>(FindObjectsInactive.Include);
        }

        private void ResolveCamera()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) _camera = FindFirstObjectByType<Camera>();
        }

        private void TryStartInterrogation()
        {
            if (_lastStartFrame == Time.frameCount) return;
            _lastStartFrame = Time.frameCount;
            if (ShouldIgnorePointer() || !CanStartInterrogation()) return;
            StartInterrogation();
        }

        private bool ContainsScreenPoint(Vector2 screenPosition)
        {
            if (_camera == null) return false;
            float depth = Mathf.Abs(_camera.transform.position.z - transform.position.z);
            Vector3 screenPoint = new Vector3(screenPosition.x, screenPosition.y, depth);
            Vector2 worldPoint = _camera.ScreenToWorldPoint(screenPoint);
            return ContainsWorldPoint(worldPoint);
        }

        private bool ContainsWorldPoint(Vector2 worldPoint)
        {
            if (_colliders == null || _colliders.Length == 0) CacheColliders();
            for (int i = 0; i < _colliders.Length; i++)
            {
                var c = _colliders[i];
                if (c != null && c.enabled && c.OverlapPoint(worldPoint)) return true;
            }
            return false;
        }

        private void SetHovered(bool isHovered)
        {
            if (_isHovered == isHovered) return;
            _isHovered = isHovered;
            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            EnsureTint();
            if (!_isHovered)
            {
                _tint.RestoreBase();
                return;
            }
            Color tint = CanStartInterrogation() ? _readyHoverTint : _lockedHoverTint;
            _tint.ApplyTint(tint, _hoverTintStrength);
        }

        private void CacheColliders() => _colliders = GetComponentsInChildren<Collider2D>(true);

        private bool ShouldIgnorePointer() =>
            _ignoreClicksOverUi && PointerInputReader.IsPointerOverUi();
    }
}
