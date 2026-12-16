using System;
using System.Collections.Generic;
using G3MM4.Interrogation;
using G3MM4.Shards;

namespace G3MM4.Cases
{
    /// <summary>
    /// Progress of the running case: current objective, completed objectives,
    /// discovered shards, interrogated NPCs and the chosen ending. Owned by
    /// the <c>CaseController</c> node; engine-free so it can be tested.
    /// </summary>
    public class CaseRuntimeState
    {
        private readonly HashSet<string> _discoveredShardIds = new HashSet<string>();
        private readonly HashSet<string> _completedObjectiveIds = new HashSet<string>();
        private readonly HashSet<string> _interrogatedNpcIds = new HashSet<string>();

        public ICaseData Case { get; private set; }
        public int CurrentObjectiveIndex { get; private set; }
        public string SelectedEndingId { get; private set; }
        public bool IsStarted => Case != null;
        public bool IsCompleted { get; private set; }

        public CaseObjective CurrentObjective
        {
            get
            {
                var objectives = Case?.Objectives;
                if (objectives == null || objectives.Count == 0)
                    return default;

                int index = Math.Min(CurrentObjectiveIndex, objectives.Count - 1);
                return objectives[index];
            }
        }

        public IReadOnlyCollection<string> DiscoveredShardIds => _discoveredShardIds;
        public IReadOnlyCollection<string> CompletedObjectiveIds => _completedObjectiveIds;
        public IReadOnlyCollection<string> InterrogatedNpcIds => _interrogatedNpcIds;

        public void Start(ICaseData caseData)
        {
            Case = caseData;
            CurrentObjectiveIndex = 0;
            SelectedEndingId = "";
            IsCompleted = false;
            _discoveredShardIds.Clear();
            _completedObjectiveIds.Clear();
            _interrogatedNpcIds.Clear();
        }

        public bool DiscoverShard(IRuneShard shard)
        {
            if (shard == null || string.IsNullOrWhiteSpace(shard.RuneId))
                return false;

            return _discoveredShardIds.Add(shard.RuneId);
        }

        public bool MarkNpcInterrogated(INpcProfile npc)
        {
            if (npc == null || string.IsNullOrWhiteSpace(npc.NpcId))
                return false;

            return _interrogatedNpcIds.Add(npc.NpcId);
        }

        public void CompleteCurrentObjective()
        {
            var objectives = Case?.Objectives;
            if (objectives == null || objectives.Count == 0)
                return;

            var objective = CurrentObjective;
            if (!string.IsNullOrWhiteSpace(objective.ObjectiveId))
                _completedObjectiveIds.Add(objective.ObjectiveId);

            if (CurrentObjectiveIndex < objectives.Count - 1)
                CurrentObjectiveIndex++;
            else
                IsCompleted = true;
        }

        public void SelectEnding(CaseEnding ending)
        {
            SelectedEndingId = ending.EndingId;
        }

        public bool HasDiscovered(IRuneShard shard)
        {
            return shard != null && shard.RuneId != null && _discoveredShardIds.Contains(shard.RuneId);
        }

        public bool HasInterrogated(INpcProfile npc)
        {
            return npc != null && npc.NpcId != null && _interrogatedNpcIds.Contains(npc.NpcId);
        }
    }
}
