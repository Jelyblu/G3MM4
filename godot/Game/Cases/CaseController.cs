using System;
using G3MM4.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Shards;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Runs one case: its progress (<see cref="State"/>), the shards found so far
    /// (<see cref="Inventory"/>) and the events every case system listens to.
    /// With <see cref="PersistAcrossScenes"/> it moves itself under the tree root,
    /// Godot's DontDestroyOnLoad, so the Room 404 scene finds the same case through
    /// <see cref="Active"/>; a second persistent controller frees itself.
    /// </summary>
    [GlobalClass]
    public partial class CaseController : Node
    {
        private static CaseController s_activeController;

        [ExportGroup("Case")]
        [Export] public CaseData CaseData { get; set; }
        [Export] public bool StartOnAwake { get; set; }
        [Export] public bool PersistAcrossScenes { get; set; } = true;

        public event Action<CaseData> CaseStarted;
        public event Action<CaseObjective> ObjectiveChanged;
        public event Action<CaseObjective> ObjectiveCompleted;
        public event Action<RuneShard> ShardDiscovered;
        public event Action<NPCProfile> NpcInterrogated;
        public event Action<CaseEnding> EndingSelected;
        public event Action<CaseData> CaseCompleted;

        public CaseRuntimeState State { get; } = new CaseRuntimeState();
        /// <summary>Unity's RuneShardInventory component; a plain object owned by the controller.</summary>
        public RuneShardInventory Inventory { get; } = new RuneShardInventory();
        public bool PersistsAcrossScenes => PersistAcrossScenes;

        private bool _discarded;

        public static CaseController Active
        {
            get
            {
                if (s_activeController != null && IsInstanceValid(s_activeController))
                    return s_activeController;

                s_activeController = SceneQuery.FindFirst<CaseController>(Engine.GetMainLoop() as SceneTree);
                return s_activeController;
            }
        }

        // Awake. _EnterTree runs again after the move to the root, so every step is idempotent.
        public override void _EnterTree()
        {
            if (PersistAcrossScenes && s_activeController != null && IsInstanceValid(s_activeController)
                && s_activeController != this)
            {
                _discarded = true;
                QueueFree();
                return;
            }

            if (PersistAcrossScenes)
                s_activeController = this;

            if (StartOnAwake && CaseData != null && !State.IsStarted)
                StartCase(CaseData);
        }

        public override void _Ready()
        {
            if (_discarded || !PersistAcrossScenes) return;
            var root = GetTree().Root;
            if (GetParent() != root) CallDeferred(MethodName.MoveUnderRoot);
        }

        private void MoveUnderRoot()
        {
            if (!IsInstanceValid(this) || _discarded) return;
            var root = GetTree()?.Root;
            if (root != null && GetParent() != root) Reparent(root);
        }

        // OnDestroy: only on free, not on the exit/enter of the move under the root.
        public override void _Notification(int what)
        {
            if (what == NotificationPredelete && s_activeController == this)
                s_activeController = null;
        }

        public void StartCase()
        {
            StartCase(CaseData);
        }

        public void StartCase(CaseData caseData)
        {
            if (caseData == null)
            {
                GD.PushWarning("[CaseController] Cannot start a null case.");
                return;
            }

            CaseData = caseData;
            Inventory.Clear();
            State.Start(caseData);
            CaseStarted?.Invoke(caseData);
            ObjectiveChanged?.Invoke(State.CurrentObjective);
        }

        public bool DiscoverShard(RuneShard shard)
        {
            if (!State.IsStarted || shard == null)
                return false;

            bool changed = Inventory.Discover(shard);
            changed |= State.DiscoverShard(shard);
            if (!changed)
                return false;

            ShardDiscovered?.Invoke(shard);
            return true;
        }

        public bool DiscoverAvailableShard(int index)
        {
            if (CaseData == null || CaseData.AvailableShards == null)
                return false;
            if (index < 0 || index >= CaseData.AvailableShards.Count)
                return false;

            return DiscoverShard(CaseData.AvailableShards[index]);
        }

        public bool MarkNpcInterrogated(NPCProfile npc)
        {
            if (!State.IsStarted || npc == null)
                return false;

            if (!State.MarkNpcInterrogated(npc))
                return false;

            NpcInterrogated?.Invoke(npc);
            return true;
        }

        public bool MarkNpcInterrogated(int index)
        {
            if (CaseData == null || CaseData.Npcs == null)
                return false;
            if (index < 0 || index >= CaseData.Npcs.Count)
                return false;

            return MarkNpcInterrogated(CaseData.Npcs[index]);
        }

        public void CompleteCurrentObjective()
        {
            if (!State.IsStarted || State.IsCompleted)
                return;

            var completed = State.CurrentObjective;
            State.CompleteCurrentObjective();
            ObjectiveCompleted?.Invoke(completed);

            if (State.IsCompleted)
                CaseCompleted?.Invoke(CaseData);
            else
                ObjectiveChanged?.Invoke(State.CurrentObjective);
        }

        public bool SelectEnding(int index)
        {
            if (CaseData == null || CaseData.Endings == null)
                return false;
            if (index < 0 || index >= CaseData.Endings.Count)
                return false;

            var endingData = CaseData.Endings[index];
            var ending = endingData != null ? endingData.ToEnding() : default;
            State.SelectEnding(ending);
            EndingSelected?.Invoke(ending);
            return true;
        }
    }
}
