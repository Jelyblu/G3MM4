using System.Collections.Generic;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// "Módulos" window of the Lobby: lists discovered shards, shows RAM use and active synergies,
    /// and forwards clicks to <see cref="LobbyLoadoutController"/>. Pure view; owns no rules.
    /// </summary>
    [GlobalClass]
    public partial class LobbyLoadoutPanel : Node
    {
        [Export] public LobbyLoadoutController LoadoutController { get; set; }
        [Export] public Control Window { get; set; }
        [Export] public BaseButton OpenButton { get; set; }
        [Export] public BaseButton CloseButton { get; set; }
        [Export] public BaseButton ClearButton { get; set; }

        [ExportGroup("List")]
        [Export] public Container RowContainer { get; set; }
        /// <summary>res://Scenes/UI/Lobby/ShardLoadoutRow.tscn (Unity's row prefab).</summary>
        [Export] public PackedScene RowScene { get; set; }
        [Export] public Control EmptyLabel { get; set; }

        [ExportGroup("Summary")]
        [Export] public Label RamLabel { get; set; }
        [Export] public Label SynergyLabel { get; set; }
        [Export] public Label FeedbackLabel { get; set; }

        private readonly List<ShardLoadoutRow> _rows = new List<ShardLoadoutRow>();

        public override void _EnterTree()
        {
            if (OpenButton != null) OpenButton.Pressed += Open;
            if (CloseButton != null) CloseButton.Pressed += Close;
            if (ClearButton != null) ClearButton.Pressed += HandleClear;
            if (LoadoutController != null) LoadoutController.LoadoutChanged += Render;
            if (Window != null) Window.Visible = false;
        }

        public override void _ExitTree()
        {
            if (OpenButton != null && IsInstanceValid(OpenButton)) OpenButton.Pressed -= Open;
            if (CloseButton != null && IsInstanceValid(CloseButton)) CloseButton.Pressed -= Close;
            if (ClearButton != null && IsInstanceValid(ClearButton)) ClearButton.Pressed -= HandleClear;
            if (LoadoutController != null && IsInstanceValid(LoadoutController)) LoadoutController.LoadoutChanged -= Render;
        }

        public void Open()
        {
            if (Window != null) Window.Visible = true;
            SetFeedback("");
            Render();
        }

        public void Close()
        {
            if (Window != null) Window.Visible = false;
        }

        private void HandleClear()
        {
            LoadoutController?.ClearLoadout();
            SetFeedback("Módulos desinstalados.");
        }

        private void HandleRowClicked(ShardLoadoutRow row)
        {
            var loadout = LoadoutController?.Loadout;
            if (loadout == null || row.Shard == null) return;

            if (loadout.IsEquipped(row.Shard))
            {
                LoadoutController.Uninstall(row.Shard);
                SetFeedback("");
                return;
            }
            var result = LoadoutController.Install(row.Shard);
            SetFeedback(result == ShardEquipResult.NotEnoughRam
                ? "No hay RAM suficiente. Quita un módulo primero."
                : "");
        }

        private void Render()
        {
            if (LoadoutController == null || !LoadoutController.IsReady) return;
            var loadout = LoadoutController.Loadout;
            var shards = LoadoutController.AvailableShards;

            EnsureRows(shards.Count);
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < shards.Count;
                _rows[i].Visible = used;
                if (!used) continue;
                var shard = shards[i];
                _rows[i].Bind(shard, loadout.CostOf(shard), loadout.IsEquipped(shard), loadout.CanEquip(shard));
            }

            if (EmptyLabel != null) EmptyLabel.Visible = shards.Count == 0;
            if (RamLabel != null) RamLabel.Text = $"RAM: {loadout.UsedRam}/{loadout.RamCapacity}";
            if (SynergyLabel != null) SynergyLabel.Text = ShardSynergyEffectText.DescribeAll(LoadoutController.ActiveSynergies);
        }

        // Rows are instances of the row scene, the way Unity instantiated its prefab.
        private void EnsureRows(int count)
        {
            if (RowScene == null || RowContainer == null) return;
            while (_rows.Count < count)
            {
                var row = RowScene.Instantiate<ShardLoadoutRow>();
                RowContainer.AddChild(row);
                row.Clicked += HandleRowClicked;
                _rows.Add(row);
            }
        }

        private void SetFeedback(string text)
        {
            if (FeedbackLabel != null) FeedbackLabel.Text = text;
        }
    }
}
