using System;
using System.Collections;
using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Shards.Runtime;
using UnityEngine;

namespace G3MM4.Gameplay.Lobby.Runtime
{
    /// <summary>
    /// Lobby side of the shard loadout (GDD §5.5): turns discovered shard ids
    /// into assets, lets the player install them within the RAM limit, saves
    /// the choice through <see cref="LobbyController"/>, and hands a snapshot
    /// to <see cref="ShardLoadoutSession"/> when a case starts.
    /// Lives on its own object in the Lobby scene because a reloaded Lobby
    /// destroys its duplicate LobbyController object.
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyLoadoutController : MonoBehaviour
    {
        [SerializeField] private RuneShardCatalog _catalog;
        [SerializeField] private ShardLoadoutConfig _config;

        private LobbyController _lobby;
        private ShardLoadout _loadout;
        private readonly List<RuneShard> _available = new List<RuneShard>();

        public event Action LoadoutChanged;

        public bool IsReady => _lobby != null && _loadout != null;
        public ShardLoadout Loadout => _loadout;
        public IReadOnlyList<RuneShard> AvailableShards => _available;

        public IReadOnlyList<ShardSynergy> ActiveSynergies =>
            _loadout != null && _config != null
                ? ShardSynergyResolver.Resolve(_loadout.Equipped, _config.Synergies)
                : new List<ShardSynergy>();

        private void OnEnable()
        {
            if (_catalog == null || _config == null)
            {
                Debug.LogWarning("[LobbyLoadoutController] Catalog or config missing — run G3MM4/Data/Seed Shard Loadout.");
                return;
            }
            StartCoroutine(BindWhenLobbyAvailable());
        }

        private void OnDisable()
        {
            if (_lobby == null) return;
            _lobby.CaseEntered -= HandleCaseEntered;
            _lobby.StateChanged -= HandleStateChanged;
            _lobby = null;
        }

        // LobbyController may Awake after us on scene start.
        private IEnumerator BindWhenLobbyAvailable()
        {
            while (LobbyController.Active == null) yield return null;
            _lobby = LobbyController.Active;
            _lobby.CaseEntered += HandleCaseEntered;
            _lobby.StateChanged += HandleStateChanged;
            _loadout = _config.CreateLoadout();
            Reload();
        }

        /// <summary>Installs a discovered shard if G3MM4 has RAM for it.</summary>
        public ShardEquipResult Install(RuneShard shard)
        {
            if (!IsReady || shard == null || !_available.Contains(shard)) return ShardEquipResult.NoShard;
            var result = _loadout.TryEquip(shard);
            if (result == ShardEquipResult.Equipped) Save();
            return result;
        }

        public bool Uninstall(RuneShard shard)
        {
            if (!IsReady || !_loadout.Unequip(shard)) return false;
            Save();
            return true;
        }

        public void ClearLoadout()
        {
            if (!IsReady) return;
            _loadout.Clear();
            Save();
        }

        private void Save()
        {
            _lobby.SaveEquippedShards(_loadout.EquippedIds());   // raises StateChanged → Reload
        }

        private void HandleStateChanged(LobbyState state) => Reload();

        private void Reload()
        {
            var state = _lobby.State;
            _available.Clear();
            foreach (var id in state.discoveredShardIds)
            {
                var shard = _catalog.Find(id);
                if (shard != null && !_available.Contains(shard)) _available.Add(shard);
            }

            var saved = new List<RuneShard>();
            foreach (var id in state.equippedShardIds)
            {
                var shard = _catalog.Find(id);
                if (shard != null && _available.Contains(shard)) saved.Add(shard);
            }
            // Shards that no longer fit (RAM lowered in the config) are just left out.
            _loadout.LoadFrom(saved);
            LoadoutChanged?.Invoke();
        }

        private void HandleCaseEntered(CaseData caseData)
        {
            if (!IsReady) return;
            ShardLoadoutSession.Set(new ShardLoadoutSnapshot(_loadout.Equipped, ActiveSynergies));
        }
    }
}
