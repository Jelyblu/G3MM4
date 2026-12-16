using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// "Módulos" window of the Lobby: lists discovered shards, shows RAM use
    /// and active synergies, and forwards clicks to
    /// <see cref="LobbyLoadoutController"/>. Pure view; owns no rules.
    /// </summary>
    public class LobbyLoadoutPanel : MonoBehaviour
    {
        [SerializeField] private LobbyLoadoutController _loadoutController;
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _clearButton;

        [Header("List")]
        [SerializeField] private RectTransform _rowContainer;
        [SerializeField] private ShardLoadoutRow _rowPrefab;
        [SerializeField] private TextMeshProUGUI _emptyLabel;

        [Header("Summary")]
        [SerializeField] private TextMeshProUGUI _ramLabel;
        [SerializeField] private TextMeshProUGUI _synergyLabel;
        [SerializeField] private TextMeshProUGUI _feedbackLabel;

        private readonly List<ShardLoadoutRow> _rows = new List<ShardLoadoutRow>();

        private void OnEnable()
        {
            if (_openButton != null) _openButton.onClick.AddListener(Open);
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
            if (_clearButton != null) _clearButton.onClick.AddListener(HandleClear);
            if (_loadoutController != null) _loadoutController.LoadoutChanged += Render;
            if (_window != null) _window.SetActive(false);
        }

        private void OnDisable()
        {
            if (_openButton != null) _openButton.onClick.RemoveListener(Open);
            if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
            if (_clearButton != null) _clearButton.onClick.RemoveListener(HandleClear);
            if (_loadoutController != null) _loadoutController.LoadoutChanged -= Render;
        }

        public void Open()
        {
            if (_window != null) _window.SetActive(true);
            SetFeedback("");
            Render();
        }

        public void Close()
        {
            if (_window != null) _window.SetActive(false);
        }

        private void HandleClear()
        {
            if (_loadoutController != null) _loadoutController.ClearLoadout();
            SetFeedback("Módulos desinstalados.");
        }

        private void HandleRowClicked(ShardLoadoutRow row)
        {
            var loadout = _loadoutController != null ? _loadoutController.Loadout : null;
            if (loadout == null || row.Shard == null) return;

            if (loadout.IsEquipped(row.Shard))
            {
                _loadoutController.Uninstall(row.Shard);
                SetFeedback("");
                return;
            }
            var result = _loadoutController.Install(row.Shard);
            SetFeedback(result == ShardEquipResult.NotEnoughRam
                ? "No hay RAM suficiente. Quita un módulo primero."
                : "");
        }

        private void Render()
        {
            if (_loadoutController == null || !_loadoutController.IsReady) return;
            var loadout = _loadoutController.Loadout;
            var shards = _loadoutController.AvailableShards;

            EnsureRows(shards.Count);
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < shards.Count;
                _rows[i].gameObject.SetActive(used);
                if (!used) continue;
                var shard = shards[i];
                _rows[i].Bind(shard, loadout.CostOf(shard), loadout.IsEquipped(shard), loadout.CanEquip(shard));
            }

            if (_emptyLabel != null) _emptyLabel.gameObject.SetActive(shards.Count == 0);
            if (_ramLabel != null) _ramLabel.text = $"RAM: {loadout.UsedRam}/{loadout.RamCapacity}";
            if (_synergyLabel != null) _synergyLabel.text = DescribeSynergies();
        }

        private string DescribeSynergies() =>
            ShardSynergyEffectText.DescribeAll(_loadoutController.ActiveSynergies);

        private void EnsureRows(int count)
        {
            if (_rowPrefab == null || _rowContainer == null) return;
            while (_rows.Count < count)
            {
                var row = Instantiate(_rowPrefab, _rowContainer);
                row.Clicked += HandleRowClicked;
                _rows.Add(row);
            }
        }

        private void SetFeedback(string text)
        {
            if (_feedbackLabel != null) _feedbackLabel.text = text;
        }
    }
}
