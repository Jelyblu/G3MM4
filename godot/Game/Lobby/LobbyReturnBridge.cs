using G3MM4.Game.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Shards;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// Drop-in bridge from a case scene back to <see cref="LobbyController"/>: forwards its wired
    /// <see cref="CaseController"/>'s shards, interrogations and completion into the Lobby's saved
    /// state, then returns to the Lobby after a delay so the ending can be read.
    /// </summary>
    [GlobalClass]
    public partial class LobbyReturnBridge : Node
    {
        /// <summary>The case this bridge reports; wired in the case scene.</summary>
        [Export] public CaseController CaseController { get; set; }

        [ExportGroup("Return")]
        /// <summary>Scene loaded after the case ends (Unity's scene name "Lobby"). Empty disables the return.</summary>
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";
        /// <summary>Seconds before the Lobby loads, so the ending panel can be read.</summary>
        [Export(PropertyHint.Range, "0,30,0.1,or_greater")] public float ReturnDelaySeconds { get; set; } = 4f;

        [ExportGroup("Forwarding")]
        /// <summary>Report ShardDiscovered so the global vocabulary tracks correctly.</summary>
        [Export] public bool ForwardShards { get; set; } = true;
        /// <summary>Report NpcInterrogated to the Lobby.</summary>
        [Export] public bool ForwardInterrogations { get; set; } = true;

        private CaseController _caseController;
        private bool _returning;

        public override void _EnterTree()
        {
            _caseController = CaseController.Resolve(this, CaseController);
            if (_caseController == null)
            {
                GD.PushWarning("[LobbyReturnBridge] No CaseController found; disabling.");
                return;
            }

            _caseController.CaseCompleted += HandleCaseCompleted;
            if (ForwardShards) _caseController.ShardDiscovered += HandleShardDiscovered;
            if (ForwardInterrogations) _caseController.NpcInterrogated += HandleNpcInterrogated;
        }

        public override void _ExitTree()
        {
            if (_caseController == null) return;
            if (IsInstanceValid(_caseController))
            {
                _caseController.CaseCompleted -= HandleCaseCompleted;
                _caseController.ShardDiscovered -= HandleShardDiscovered;
                _caseController.NpcInterrogated -= HandleNpcInterrogated;
            }
            _caseController = null;
        }

        private void HandleShardDiscovered(RuneShard shard)
        {
            if (shard == null) return;
            LobbyController.Resolve(this)?.ReportShardDiscovered(shard.RuneId);
        }

        private void HandleNpcInterrogated(NPCProfile npc) => LobbyController.Resolve(this)?.ReportNpcInterrogated();

        private void HandleCaseCompleted(CaseData caseData)
        {
            var lobby = LobbyController.Resolve(this);
            if (lobby == null || caseData == null)
            {
                GD.PushWarning("[LobbyReturnBridge] No LobbyController active: case completion not persisted.");
                return;
            }

            string endingId = _caseController != null && IsInstanceValid(_caseController)
                ? _caseController.State.SelectedEndingId ?? ""
                : "";
            lobby.ReportCaseCompleted(caseData, endingId);

            if (!string.IsNullOrWhiteSpace(LobbyScenePath)) ReturnAfterDelay();
        }

        private async void ReturnAfterDelay()
        {
            if (_returning) return;
            _returning = true;
            if (ReturnDelaySeconds > 0f)
                await ToSignal(GetTree().CreateTimer(ReturnDelaySeconds), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree() || string.IsNullOrWhiteSpace(LobbyScenePath)) return;
            var error = GetTree().ChangeSceneToFile(LobbyScenePath);
            if (error != Error.Ok) { GD.PushError($"[LobbyReturnBridge] Could not load {LobbyScenePath}: {error}."); return; }
            ReleasePersistentController();
        }

        // A finished case that persisted under the root would otherwise stay Active, and the next time
        // the case is entered its fresh controller would discard itself in favour of the completed one.
        private void ReleasePersistentController()
        {
            var controller = _caseController;
            if (controller != null && IsInstanceValid(controller) && controller.GetParent() == GetTree().Root)
                controller.QueueFree();
        }
    }
}
