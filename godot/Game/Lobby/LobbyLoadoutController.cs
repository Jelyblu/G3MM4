using System;
using System.Collections.Generic;
using G3MM4.Game.Cases;
using G3MM4.Game.Shards;
using G3MM4.Lobby;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// Lobby side of the shard loadout (GDD §5.5): turns discovered shard ids into shards, lets the
    /// player install them within the RAM limit, saves the choice through <see cref="LobbyController"/>
    /// and hands a snapshot to <see cref="ShardLoadoutSession"/> when a case starts. A node of the Lobby
    /// scene, not of the autoload, so it is rebuilt with the scene like in Unity.
    /// </summary>
    [GlobalClass]
    public partial class LobbyLoadoutController : Node
    {
        [Export] public RuneShardCatalog Catalog { get; set; }
        [Export] public ShardLoadoutConfig Config { get; set; }

        private LobbyController _lobby;
        private ShardLoadout _loadout;
        private readonly List<RuneShard> _available = new List<RuneShard>();

        public event Action LoadoutChanged;

        public bool IsReady => _lobby != null && _loadout != null;
        public ShardLoadout Loadout => _loadout;
        public IReadOnlyList<RuneShard> AvailableShards => _available;

        public IReadOnlyList<ShardSynergy> ActiveSynergies =>
            _loadout != null && Config != null
                ? ShardSynergyResolver.Resolve(_loadout.Equipped, ((IShardLoadoutConfig)Config).Synergies)
                : new List<ShardSynergy>();

        public override void _EnterTree()
        {
            if (Catalog == null || Config == null)
            {
                GD.PushWarning("[LobbyLoadoutController] Catalog or config missing: assign Data/Shards/RuneShardCatalog.tres and ShardLoadoutConfig.tres.");
                SetProcess(false);
                return;
            }
            // The LobbyController autoload is normally there already; Unity waited for it, and so do we.
            SetProcess(!TryBind());
        }

        public override void _Process(double delta)
        {
            // A node that overrides _Process is switched on when it becomes ready, so the guard is here too.
            if (Catalog == null || Config == null || TryBind()) SetProcess(false);
        }

        public override void _ExitTree()
        {
            if (_lobby == null) return;
            if (IsInstanceValid(_lobby))
            {
                _lobby.CaseEntered -= HandleCaseEntered;
                _lobby.StateChanged -= HandleStateChanged;
            }
            _lobby = null;
        }

        private bool TryBind()
        {
            if (_lobby != null) return true;
            var lobby = LobbyController.Resolve(this);
            if (lobby == null) return false;
            if (Catalog == null || Config == null) return true;
            // Built before subscribing, so a failing config never leaves a handler that throws on every StateChanged.
            _loadout ??= Config.CreateLoadout();
            _lobby = lobby;
            _lobby.CaseEntered += HandleCaseEntered;
            _lobby.StateChanged += HandleStateChanged;
            Reload();
            return true;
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

        // Raises StateChanged, which reloads.
        private void Save() => _lobby.SaveEquippedShards(_loadout.EquippedIds());

        private void HandleStateChanged(LobbyState state) => Reload();

        private void Reload()
        {
            var state = _lobby.State;
            _available.Clear();
            foreach (var id in state.discoveredShardIds)
            {
                var shard = Catalog.Find(id);
                if (shard != null && !_available.Contains(shard)) _available.Add(shard);
            }

            var saved = new List<IRuneShard>();
            foreach (var id in state.equippedShardIds)
            {
                var shard = Catalog.Find(id);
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
