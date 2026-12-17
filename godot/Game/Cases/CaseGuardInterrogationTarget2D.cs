using G3MM4.Game.Cases.UI;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Player;
using G3MM4.Game.Shared;
using G3MM4.Game.Shared.UI;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// A 2D area that, when clicked/tapped, launches an interrogation
    /// against an NPC — gated by <see cref="CaseRelevantObjectGate"/>. Hover
    /// paints the sprites cyan when unlocked, grey when locked. Unity polled
    /// the pointer each frame; here hover follows the viewport mouse and the
    /// press arrives as an unhandled input event, so a click a Control took
    /// never reaches the guard.
    /// </summary>
    [GlobalClass]
    public partial class CaseGuardInterrogationTarget2D : Area2D
    {
        /// <summary>Every guard in the tree; <see cref="CaseInterestInput2D"/> asks them before scanning an object.</summary>
        public const string Group = "case_guard_targets";

        [ExportGroup("Gate")]
        [Export] public CaseRelevantObjectGate RelevantObjectGate { get; set; }
        [Export] public bool RequireGateUnlock { get; set; } = true;

        [ExportGroup("Interrogation")]
        [Export] public InterrogationGameUI InterrogationUI { get; set; }
        [Export] public NPCProfile NpcProfile { get; set; }
        [Export] public CaseInterestInspectionUI InspectionUiToClose { get; set; }
        [Export] public bool CloseInspectionUiOnStart { get; set; } = true;

        [ExportGroup("Input")]
        [Export] public bool IgnoreClicksOverUi { get; set; } = true;

        [ExportGroup("Hover")]
        [Export] public Color ReadyHoverTint { get; set; } = new Color(0.1f, 0.95f, 1f, 1f);
        [Export] public Color LockedHoverTint { get; set; } = new Color(0.55f, 0.55f, 0.6f, 1f);
        [Export(PropertyHint.Range, "0,1")] public float HoverTintStrength { get; set; } = 0.45f;

        private SpriteTintCache _tint;
        private bool _isHovered;
        private ulong _lastStartFrame = ulong.MaxValue;

        public override void _EnterTree() => AddToGroup(Group);

        public override void _Ready()
        {
            InputPickable = false;
            RelevantObjectGate = CaseController.ResolveChild(RelevantObjectGate);
            CheckWires();
            EnsureTint().Cache();
        }

        public override void _ExitTree() => _tint?.RestoreBase();

        public override void _Process(double delta)
        {
            // Unity cleared the hover when no pointer was present (a touch released).
            if (!PointerInputReader.HasPointer() || ShouldIgnorePointer() || !IsVisibleInTree())
            {
                SetHovered(false);
                return;
            }
            SetHovered(ContainsScreenPoint(PointerInputReader.GetPointerPosition(GetViewport())));
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (!PointerInputReader.TryGetPressedScreenPosition(inputEvent, out Vector2 screen)) return;
            if (!IsVisibleInTree() || ShouldIgnorePointer()) return;
            bool contains = ContainsScreenPoint(screen);
            SetHovered(contains);
            if (contains) TryStartInterrogation();
        }

        // ── Public ───────────────────────────────────────────────────────

        public bool CanStartInterrogation()
        {
            if (!RequireGateUnlock) return true;
            return RequiredWire.Check(this, RelevantObjectGate, nameof(RelevantObjectGate))
                && RelevantObjectGate.IsUnlocked;
        }

        public void StartInterrogation()
        {
            if (!RequiredWire.Check(this, InterrogationUI, nameof(InterrogationUI))) return;
            if (CloseInspectionUiOnStart && RequiredWire.Check(this, InspectionUiToClose, nameof(InspectionUiToClose)))
                InspectionUiToClose.Hide();
            InterrogationUI.BeginInterrogation(NpcProfile);
        }

        /// <summary>
        /// True when a press at this screen point starts this guard's interrogation. The interest
        /// objects ask it first, so a guard drawn over an object takes the click instead of scanning it too.
        /// </summary>
        public bool TakesPressAt(Vector2 screenPosition) =>
            IsInsideTree() && IsVisibleInTree() && !ShouldIgnorePointer()
            && CanStartInterrogation() && ContainsScreenPoint(screenPosition);

        /// <summary>True when an enabled collision shape of this area contains the world point.</summary>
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
            foreach (Godot.Collections.Dictionary hit in hits)
            {
                using (hit) found |= hit["collider"].AsGodotObject() == this;
            }
            return found;
        }

        // ── Internals ────────────────────────────────────────────────────

        private SpriteTintCache EnsureTint() => _tint ??= new SpriteTintCache(this);

        private void CheckWires()
        {
            if (RequireGateUnlock) RequiredWire.Check(this, RelevantObjectGate, nameof(RelevantObjectGate));
            RequiredWire.Check(this, InterrogationUI, nameof(InterrogationUI));
            if (CloseInspectionUiOnStart) RequiredWire.Check(this, InspectionUiToClose, nameof(InspectionUiToClose));
        }

        private void TryStartInterrogation()
        {
            ulong frame = Engine.GetProcessFrames();
            if (_lastStartFrame == frame) return;
            _lastStartFrame = frame;
            if (ShouldIgnorePointer() || !CanStartInterrogation()) return;
            StartInterrogation();
        }

        private bool ContainsScreenPoint(Vector2 screenPosition) =>
            ContainsWorldPoint(PointerInputReader.ScreenToWorld(GetViewport(), screenPosition));

        private void SetHovered(bool isHovered)
        {
            if (_isHovered == isHovered) return;
            _isHovered = isHovered;
            EnsureTint();
            if (!_isHovered)
            {
                _tint.RestoreBase();
                return;
            }
            _tint.ApplyTint(CanStartInterrogation() ? ReadyHoverTint : LockedHoverTint, HoverTintStrength);
        }

        private bool ShouldIgnorePointer() =>
            IgnoreClicksOverUi && PointerInputReader.IsPointerOverUi(GetViewport());
    }
}
