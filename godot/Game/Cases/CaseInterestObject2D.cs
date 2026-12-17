using System;
using G3MM4.Cases;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Prompts;
using G3MM4.Game.Shards;
using G3MM4.Game.Shared;
using Godot;
using Godot.Collections;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// A 2D scene object the player can hover and click to scan for a
    /// language shard. On a successful scan the object's <see cref="RuneShard"/>
    /// is discovered via <see cref="CaseController.DiscoverShard"/> and the
    /// inspection UI is populated. Visual state is delegated to
    /// <see cref="CaseInterestSpriteHighlighter"/>; text rendering to
    /// <see cref="CaseInterestTextBuilder"/>. Hover and clicks come from
    /// <see cref="CaseInterestInput2D"/>; the area's collision shapes are its hit area.
    /// Every instance joins <see cref="Group"/>, which is how the input router and the
    /// <see cref="CaseRelevantObjectGate"/> see all the objects of the scene.
    /// </summary>
    [GlobalClass]
    public partial class CaseInterestObject2D : Area2D
    {
        /// <summary>Every interest object in the tree; joined on enter, so no scene has to list them.</summary>
        public const string Group = "case_interest_objects";

        public event Action<CaseInterestObject2D, bool> Scanned;

        [ExportGroup("Case")]
        [Export] public CaseController CaseController { get; set; }
        [Export] public CaseInterestInspectionUI InspectionUi { get; set; }
        [Export] public CaseInterestObjectKind Kind { get; set; } = CaseInterestObjectKind.Trash;
        [Export] public RuneShard RewardShard { get; set; }
        [Export] public bool StartCaseIfNeeded { get; set; } = true;
        [Export] public bool RequireShardInActiveCase { get; set; } = true;

        [ExportGroup("Inspection")]
        /// <summary>Unity's _displayName. Empty = derived from the node name.</summary>
        [Export] public string DisplayNameRaw { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string CaseInformation { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string IrrelevantInformation { get; set; } = "";

        [ExportGroup("Hover")]
        [Export] public Color HoverTint { get; set; } = new Color(0.1f, 0.95f, 1f, 1f);
        [Export(PropertyHint.Range, "0,1")] public float HoverTintStrength { get; set; } = 0.55f;
        [Export] public Color CollectedTint { get; set; } = new Color(0.45f, 1f, 0.55f, 1f);

        [ExportGroup("Prompt Override")]
        /// <summary>
        /// Optional prompt that overrides the built-in Marius detective template. Placeholders:
        /// {DisplayName}, {Classification}, {ShardLine}, {NewShard}, {ScanInformation}.
        /// </summary>
        [Export] public PromptAsset DetectivePromptOverride { get; set; }

        private CaseInterestSpriteHighlighter _highlighter;
        private bool _isHovered;

        public bool HasBeenScanned { get; private set; }
        public bool IsUseful => Kind == CaseInterestObjectKind.Useful;

        public string DisplayName => string.IsNullOrWhiteSpace(DisplayNameRaw)
            ? ObjectNameToTitle(Name) : DisplayNameRaw;

        public Texture2D PreviewSprite => Highlighter.FirstSprite;
        public Color PreviewColor => Highlighter.FirstColor;

        public override void _EnterTree() => AddToGroup(Group);

        public override void _Ready()
        {
            CaseController = CaseController.Resolve(this, CaseController);
            RequiredWire.Check(this, InspectionUi, nameof(InspectionUi));
            // Unity's OnMouse* callbacks never fired (Input System only); CaseInterestInput2D drives hover and clicks.
            InputPickable = false;
            Highlighter.Cache();
            if (Kind == CaseInterestObjectKind.Useful && RewardShard == null)
                GD.PushWarning($"[CaseInterestObject2D] Useful object '{Name}' has no reward shard.");
        }

        public override void _ExitTree() => Highlighter.RestoreBase();

        public void SetHovered(bool isHovered)
        {
            if (_isHovered == isHovered) return;
            _isHovered = isHovered;
            ApplyRestingVisual();
        }

        /// <summary>True when an enabled collision shape of this object contains the world point.</summary>
        public bool ContainsWorldPoint(Vector2 worldPoint)
        {
            if (!IsInsideTree()) return false;
            var query = new PhysicsPointQueryParameters2D
            {
                Position = worldPoint,
                CollideWithAreas = true,
                CollideWithBodies = false,
                CollisionMask = CollisionLayer,
            };
            // Disposed here: an undisposed result is released by a finalizer that can run after engine shutdown.
            var hits = GetWorld2D().DirectSpaceState.IntersectPoint(query, 32);
            using var native = (Godot.Collections.Array)hits;
            bool found = false;
            foreach (Dictionary hit in hits)
            {
                using (hit) found |= hit["collider"].AsGodotObject() == this;
            }
            return found;
        }

        public bool Scan()
        {
            HasBeenScanned = true;

            if (!IsUseful || RewardShard == null || !EnsureCaseController())
                return FinishScan(false);

            if (StartCaseIfNeeded && !CaseController.State.IsStarted)
                CaseController.StartCase();

            if (RequireShardInActiveCase && !IsRewardShardAvailableInCase())
            {
                GD.PushWarning($"[CaseInterestObject2D] Shard '{RewardShard.ResourcePath}' is not available in the active case.");
                return FinishScan(false);
            }

            bool discovered = CaseController.DiscoverShard(RewardShard);
            return FinishScan(discovered);
        }

        public string BuildInspectionInfo() =>
            CaseInterestTextBuilder.BuildInspection(IsUseful, CaseInformation, IrrelevantInformation, RewardShard);

        public string BuildDetectivePrompt(bool shardWasNew) =>
            CaseInterestTextBuilder.BuildDetectivePrompt(
                DisplayName, IsUseful, RewardShard, shardWasNew, BuildInspectionInfo(),
                DetectivePromptOverride);

        private CaseInterestSpriteHighlighter Highlighter =>
            _highlighter ??= new CaseInterestSpriteHighlighter(this, HoverTint, HoverTintStrength, CollectedTint);

        private bool EnsureCaseController()
        {
            CaseController = CaseController.Resolve(this, CaseController);
            if (CaseController != null) return true;
            GD.PushWarning($"[CaseInterestObject2D] '{Name}' cannot find a CaseController.");
            return false;
        }

        private bool FinishScan(bool discovered)
        {
            ApplyRestingVisual();
            ShowInspection(discovered);
            Scanned?.Invoke(this, discovered);
            return discovered;
        }

        private bool IsRewardShardAvailableInCase()
        {
            var available = CaseController.CaseData?.AvailableShards;
            if (available == null || available.Count == 0) return true;

            foreach (var shard in available)
                if (shard == RewardShard) return true;
            return false;
        }

        private void ShowInspection(bool shardWasNew)
        {
            if (RequiredWire.Check(this, InspectionUi, nameof(InspectionUi)))
                InspectionUi.Show(this, shardWasNew);
        }

        private void ApplyRestingVisual()
        {
            bool collected =
                HasBeenScanned && IsUseful && RewardShard != null &&
                CaseController != null && IsInstanceValid(CaseController) &&
                CaseController.Inventory.IsDiscovered(RewardShard);

            if (collected)        Highlighter.ApplyCollected();
            else if (_isHovered)  Highlighter.ApplyHovered();
            else                  Highlighter.ApplyResting();
        }

        private static string ObjectNameToTitle(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName)) return "Object";
            return objectName.Replace("Interest_", "").Replace("_", " ").Trim();
        }
    }
}
