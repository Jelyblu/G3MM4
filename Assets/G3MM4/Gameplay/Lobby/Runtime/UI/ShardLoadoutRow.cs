using System;
using G3MM4.Gameplay.Shards.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>One discovered shard in the Lobby loadout list, with its install/remove button.</summary>
    public class ShardLoadoutRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _wordLabel;
        [SerializeField] private TextMeshProUGUI _detailLabel;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TextMeshProUGUI _actionLabel;
        [SerializeField] private Image _equippedHighlight;

        public event Action<ShardLoadoutRow> Clicked;
        public RuneShard Shard { get; private set; }

        private void Awake()
        {
            if (_actionButton != null) _actionButton.onClick.AddListener(() => Clicked?.Invoke(this));
        }

        public void Bind(RuneShard shard, int ramCost, bool equipped, bool canInstall)
        {
            Shard = shard;
            if (_wordLabel != null)
                _wordLabel.text = !string.IsNullOrWhiteSpace(shard.AncestralWord) ? shard.AncestralWord : shard.DisplayName;
            if (_detailLabel != null)
                _detailLabel.text = $"{RarityName(shard.Rarity)} · {ramCost} RAM · {shard.TopicTag}";
            if (_actionLabel != null) _actionLabel.text = equipped ? "Quitar" : "Instalar";
            if (_actionButton != null) _actionButton.interactable = equipped || canInstall;
            if (_equippedHighlight != null) _equippedHighlight.enabled = equipped;
        }

        public static string RarityName(RuneShardRarity rarity)
        {
            switch (rarity)
            {
                case RuneShardRarity.Rare: return "Raro";
                case RuneShardRarity.Epic: return "Épico";
                default: return "Común";
            }
        }
    }
}
