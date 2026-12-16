using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Cases.Data;

namespace G3MM4.Gameplay.Cases.Runtime
{
    [Serializable]
    public class CaseRuntimeState
    {
        private readonly HashSet<string> _discoveredShardIds = new HashSet<string>();
        private readonly HashSet<string> _completedObjectiveIds = new HashSet<string>();
        private readonly HashSet<string> _interrogatedNpcIds = new HashSet<string>();

        public CaseData Case { get; private set; }
        public int CurrentObjectiveIndex { get; private set; }
        public string SelectedEndingId { get; private set; }
        public bool IsStarted => Case != null;
        public bool IsCompleted { get; private set; }

        public CaseObjective CurrentObjective
        {
            get
            {
                if (Case == null || Case.Objectives == null || Case.Objectives.Length == 0)
                    return default;

                int index = Math.Min(CurrentObjectiveIndex, Case.Objectives.Length - 1);
                return Case.Objectives[index];
            }
        }

        public IReadOnlyCollection<string> DiscoveredShardIds => _discoveredShardIds;
        public IReadOnlyCollection<string> CompletedObjectiveIds => _completedObjectiveIds;
        public IReadOnlyCollection<string> InterrogatedNpcIds => _interrogatedNpcIds;

        public void Start(CaseData caseData)
        {
            Case = caseData;
            CurrentObjectiveIndex = 0;
            SelectedEndingId = "";
            IsCompleted = false;
            _discoveredShardIds.Clear();
            _completedObjectiveIds.Clear();
            _interrogatedNpcIds.Clear();
        }

        public bool DiscoverShard(RuneShard shard)
        {
            if (shard == null || string.IsNullOrWhiteSpace(shard.RuneId))
                return false;

            return _discoveredShardIds.Add(shard.RuneId);
        }

        public bool MarkNpcInterrogated(NPCProfile npc)
        {
            if (npc == null || string.IsNullOrWhiteSpace(npc.NpcId))
                return false;

            return _interrogatedNpcIds.Add(npc.NpcId);
        }

        public void CompleteCurrentObjective()
        {
            if (Case == null || Case.Objectives == null || Case.Objectives.Length == 0)
                return;

            var objective = CurrentObjective;
            if (!string.IsNullOrWhiteSpace(objective.ObjectiveId))
                _completedObjectiveIds.Add(objective.ObjectiveId);

            if (CurrentObjectiveIndex < Case.Objectives.Length - 1)
                CurrentObjectiveIndex++;
            else
                IsCompleted = true;
        }

        public void SelectEnding(CaseEnding ending)
        {
            SelectedEndingId = ending.EndingId;
        }

        public bool HasDiscovered(RuneShard shard)
        {
            return shard != null && _discoveredShardIds.Contains(shard.RuneId);
        }

        public bool HasInterrogated(NPCProfile npc)
        {
            return npc != null && _interrogatedNpcIds.Contains(npc.NpcId);
        }
    }
}
