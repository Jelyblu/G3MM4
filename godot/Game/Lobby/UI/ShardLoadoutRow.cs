using System;
using G3MM4.Game.Shards;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>One discovered shard in the Lobby loadout list, with its install/remove button.</summary>
    [GlobalClass]
    public partial class ShardLoadoutRow : Control
    {
        [Export] public Label WordLabel { get; set; }
        [Export] public Label DetailLabel { get; set; }
        [Export] public BaseButton ActionButton { get; set; }
        [Export] public Label ActionLabel { get; set; }
        [Export] public CanvasItem EquippedHighlight { get; set; }

        public event Action<ShardLoadoutRow> Clicked;
        public RuneShard Shard { get; private set; }

        public override void _EnterTree()
        {
            if (ActionButton != null) ActionButton.Pressed += OnPressed;
        }

        public override void _ExitTree()
        {
            if (ActionButton != null && IsInstanceValid(ActionButton)) ActionButton.Pressed -= OnPressed;
        }

        private void OnPressed() => Clicked?.Invoke(this);

        public void Bind(RuneShard shard, int ramCost, bool equipped, bool canInstall)
        {
            Shard = shard;
            if (WordLabel != null)
                WordLabel.Text = !string.IsNullOrWhiteSpace(shard.AncestralWord) ? shard.AncestralWord : shard.DisplayName;
            if (DetailLabel != null)
                DetailLabel.Text = $"{RarityName(shard.Rarity)} · {ramCost} RAM · {shard.TopicTag}";
            if (ActionLabel != null) ActionLabel.Text = equipped ? "Quitar" : "Instalar";
            if (ActionButton != null) ActionButton.Disabled = !(equipped || canInstall);
            if (EquippedHighlight != null) EquippedHighlight.Visible = equipped;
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
