using System;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Cases.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    public class CaseController : MonoBehaviour
    {
        private static CaseController s_activeController;

        [Header("Case")]
        [SerializeField] private CaseData _caseData;
        [SerializeField] private bool _startOnAwake;
        [SerializeField] private bool _persistAcrossScenes = true;

        [Header("Runtime")]
        [SerializeField] private RuneShardInventory _inventory;

        public event Action<CaseData> CaseStarted;
        public event Action<CaseObjective> ObjectiveChanged;
        public event Action<CaseObjective> ObjectiveCompleted;
        public event Action<RuneShard> ShardDiscovered;
        public event Action<NPCProfile> NpcInterrogated;
        public event Action<CaseEnding> EndingSelected;
        public event Action<CaseData> CaseCompleted;

        public CaseRuntimeState State { get; } = new CaseRuntimeState();
        public CaseData CaseData => _caseData;
        public RuneShardInventory Inventory => _inventory;
        public bool PersistsAcrossScenes => _persistAcrossScenes;

        public static CaseController Active
        {
            get
            {
                if (s_activeController != null)
                    return s_activeController;

                s_activeController = FindFirstObjectByType<CaseController>(FindObjectsInactive.Include);
                return s_activeController;
            }
        }

        private void Awake()
        {
            if (_persistAcrossScenes && s_activeController != null && s_activeController != this)
            {
                Destroy(gameObject);
                return;
            }

            if (_persistAcrossScenes)
            {
                s_activeController = this;
                DontDestroyOnLoad(gameObject);
            }

            if (_inventory == null)
                _inventory = GetComponent<RuneShardInventory>();

            if (_inventory == null)
                _inventory = gameObject.AddComponent<RuneShardInventory>();

            if (_startOnAwake && _caseData != null && !State.IsStarted)
                StartCase(_caseData);
        }

        private void OnDestroy()
        {
            if (s_activeController == this)
                s_activeController = null;
        }

        public void StartCase()
        {
            StartCase(_caseData);
        }

        public void StartCase(CaseData caseData)
        {
            if (caseData == null)
            {
                Debug.LogWarning("[CaseController] Cannot start a null case.");
                return;
            }

            _caseData = caseData;
            _inventory.Clear();
            State.Start(caseData);
            CaseStarted?.Invoke(caseData);
            ObjectiveChanged?.Invoke(State.CurrentObjective);
        }

        public bool DiscoverShard(RuneShard shard)
        {
            if (!State.IsStarted || shard == null)
                return false;

            bool changed = _inventory.Discover(shard);
            changed |= State.DiscoverShard(shard);
            if (!changed)
                return false;

            ShardDiscovered?.Invoke(shard);
            return true;
        }

        public bool DiscoverAvailableShard(int index)
        {
            if (_caseData == null || _caseData.AvailableShards == null)
                return false;
            if (index < 0 || index >= _caseData.AvailableShards.Length)
                return false;

            return DiscoverShard(_caseData.AvailableShards[index]);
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
            if (_caseData == null || _caseData.Npcs == null)
                return false;
            if (index < 0 || index >= _caseData.Npcs.Length)
                return false;

            return MarkNpcInterrogated(_caseData.Npcs[index]);
        }

        public void CompleteCurrentObjective()
        {
            if (!State.IsStarted || State.IsCompleted)
                return;

            var completed = State.CurrentObjective;
            State.CompleteCurrentObjective();
            ObjectiveCompleted?.Invoke(completed);

            if (State.IsCompleted)
                CaseCompleted?.Invoke(_caseData);
            else
                ObjectiveChanged?.Invoke(State.CurrentObjective);
        }

        public bool SelectEnding(int index)
        {
            if (_caseData == null || _caseData.Endings == null)
                return false;
            if (index < 0 || index >= _caseData.Endings.Length)
                return false;

            var ending = _caseData.Endings[index];
            State.SelectEnding(ending);
            EndingSelected?.Invoke(ending);
            return true;
        }
    }
}
