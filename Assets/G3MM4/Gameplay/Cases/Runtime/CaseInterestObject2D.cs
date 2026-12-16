using System;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace G3MM4.Gameplay.Cases.Runtime
{
    public enum CaseInterestObjectKind { Trash, Useful }

    /// <summary>
    /// A 2D scene object the player can hover and click to scan for a
    /// language shard. On a successful scan the object's <see cref="RuneShard"/>
    /// is discovered via <see cref="CaseController.DiscoverShard"/> and the
    /// inspection UI is populated. Visual state is delegated to
    /// <see cref="CaseInterestSpriteHighlighter"/>; text rendering to
    /// <see cref="CaseInterestTextBuilder"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class CaseInterestObject2D : MonoBehaviour
    {
        public event Action<CaseInterestObject2D, bool> Scanned;

        [Header("Case")]
        [SerializeField] private CaseController _caseController;
        [SerializeField] private CaseInterestInspectionUI _inspectionUi;
        [SerializeField] private CaseInterestObjectKind _kind = CaseInterestObjectKind.Trash;
        [SerializeField] private RuneShard _rewardShard;
        [SerializeField] private bool _startCaseIfNeeded = true;
        [SerializeField] private bool _requireShardInActiveCase = true;

        [Header("Inspection")]
        [SerializeField] private string _displayName;
        [TextArea(2, 5)] [SerializeField] private string _caseInformation;
        [TextArea(2, 5)] [SerializeField] private string _irrelevantInformation;

        [Header("Hover")]
        [SerializeField] private Color _hoverTint = new Color(0.1f, 0.95f, 1f, 1f);
        [Range(0f, 1f)] [SerializeField] private float _hoverTintStrength = 0.55f;
        [SerializeField] private Color _collectedTint = new Color(0.45f, 1f, 0.55f, 1f);

        [Header("Prompt Override")]
        [Tooltip("Optional PromptAsset that overrides the built-in Marius detective template. " +
                 "Placeholders supported: {DisplayName}, {Classification}, {ShardLine}, {NewShard}, {ScanInformation}.")]
        [SerializeField] private PromptAsset _detectivePromptOverride;

        private CaseInterestSpriteHighlighter _highlighter;
        private Collider2D[] _colliders = Array.Empty<Collider2D>();
        private bool _isHovered;
        private bool _hasBeenScanned;

        // ── Public read-only surface ─────────────────────────────────────

        public CaseInterestObjectKind Kind => _kind;
        public RuneShard RewardShard => _rewardShard;
        public bool HasBeenScanned => _hasBeenScanned;
        public bool IsUseful => _kind == CaseInterestObjectKind.Useful;

        public string DisplayName => string.IsNullOrWhiteSpace(_displayName)
            ? ObjectNameToTitle(name) : _displayName;

        public Sprite PreviewSprite => Highlighter.FirstSprite;
        public Color PreviewColor => Highlighter.FirstColor;

        // ── Lifecycle ────────────────────────────────────────────────────

        private void Reset() => Highlighter.Cache();

        private void Awake()
        {
            if (_caseController == null) _caseController = FindFirstObjectByType<CaseController>();
            if (_inspectionUi == null) _inspectionUi = FindFirstObjectByType<CaseInterestInspectionUI>();
            Highlighter.Cache();
            CacheColliders();
        }

        private void OnValidate()
        {
            if (_kind == CaseInterestObjectKind.Useful && _rewardShard == null)
                Debug.LogWarning($"[CaseInterestObject2D] Useful object '{name}' has no reward shard.", this);
        }

        private void OnDisable() => Highlighter.RestoreBase();

        private void OnMouseEnter() => SetHovered(true);
        private void OnMouseExit() => SetHovered(false);

        private void OnMouseDown()
        {
            if (IsPointerOverUi()) return;
            Scan();
        }

        // ── Public API ───────────────────────────────────────────────────

        public void SetHovered(bool isHovered)
        {
            if (_isHovered == isHovered) return;
            _isHovered = isHovered;
            ApplyRestingVisual();
        }

        public bool ContainsWorldPoint(Vector2 worldPoint)
        {
            if (_colliders.Length == 0) CacheColliders();
            for (int i = 0; i < _colliders.Length; i++)
            {
                var c = _colliders[i];
                if (c != null && c.enabled && c.OverlapPoint(worldPoint)) return true;
            }
            return false;
        }

        public bool Scan()
        {
            _hasBeenScanned = true;

            if (!IsUseful || _rewardShard == null || !EnsureCaseController())
                return FinishScan(false, logDiscovery: false);

            if (_startCaseIfNeeded && !_caseController.State.IsStarted)
                _caseController.StartCase();

            if (_requireShardInActiveCase && !IsRewardShardAvailableInCase())
            {
                Debug.LogWarning(
                    $"[CaseInterestObject2D] Shard '{_rewardShard.name}' is not available in the active case.", this);
                return FinishScan(false, logDiscovery: false);
            }

            bool discovered = _caseController.DiscoverShard(_rewardShard);
            if (discovered)
                Debug.Log($"[CaseInterestObject2D] '{name}' discovered shard '{_rewardShard.DisplayName}'.", this);
            return FinishScan(discovered, logDiscovery: false);
        }

        public string BuildInspectionInfo() =>
            CaseInterestTextBuilder.BuildInspection(IsUseful, _caseInformation, _irrelevantInformation, _rewardShard);

        public string BuildDetectivePrompt(bool shardWasNew) =>
            CaseInterestTextBuilder.BuildDetectivePrompt(
                DisplayName, IsUseful, _rewardShard, shardWasNew, BuildInspectionInfo(),
                _detectivePromptOverride);

        // ── Internals ────────────────────────────────────────────────────

        private CaseInterestSpriteHighlighter Highlighter =>
            _highlighter ??= new CaseInterestSpriteHighlighter(
                gameObject, _hoverTint, _hoverTintStrength, _collectedTint);

        private bool EnsureCaseController()
        {
            if (_caseController != null) return true;
            _caseController = FindFirstObjectByType<CaseController>();
            if (_caseController != null) return true;
            Debug.LogWarning($"[CaseInterestObject2D] '{name}' cannot find a CaseController.", this);
            return false;
        }

        private bool FinishScan(bool discovered, bool logDiscovery)
        {
            ApplyRestingVisual();
            ShowInspection(discovered);
            Scanned?.Invoke(this, discovered);
            return discovered;
        }

        private bool IsRewardShardAvailableInCase()
        {
            CaseData caseData = _caseController.CaseData;
            if (caseData?.AvailableShards == null || caseData.AvailableShards.Length == 0) return true;

            for (int i = 0; i < caseData.AvailableShards.Length; i++)
                if (caseData.AvailableShards[i] == _rewardShard) return true;
            return false;
        }

        private void ShowInspection(bool shardWasNew)
        {
            if (_inspectionUi == null) _inspectionUi = FindFirstObjectByType<CaseInterestInspectionUI>();
            if (_inspectionUi != null) _inspectionUi.Show(this, shardWasNew);
        }

        private void ApplyRestingVisual()
        {
            bool collected =
                _hasBeenScanned && IsUseful && _rewardShard != null &&
                _caseController != null && _caseController.Inventory != null &&
                _caseController.Inventory.IsDiscovered(_rewardShard);

            if (collected)        Highlighter.ApplyCollected();
            else if (_isHovered)  Highlighter.ApplyHovered();
            else                  Highlighter.ApplyResting();
        }

        private void CacheColliders() => _colliders = GetComponentsInChildren<Collider2D>(true);

        private static bool IsPointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private static string ObjectNameToTitle(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName)) return "Object";
            return objectName.Replace("Interest_", "").Replace("_", " ").Trim();
        }
    }
}
