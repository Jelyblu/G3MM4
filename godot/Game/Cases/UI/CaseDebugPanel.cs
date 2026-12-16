using System;
using G3MM4.Cases;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Developer panel over the running case: start it, read the current objective, discover
    /// shards, mark NPCs interrogated, pick endings and complete objectives. F2 toggles it.
    /// Unity drew it with OnGUI every frame; here it is a node tree
    /// (res://Scenes/UI/CaseDebugPanel.tscn) refreshed from the controller's events, with one
    /// CaseDebugRow instance per shard, NPC and ending.
    /// </summary>
    [GlobalClass]
    public partial class CaseDebugPanel : CanvasLayer
    {
        /// <summary>InputMap action bound to F2 in project.godot (Unity read Keyboard.current.f2Key).</summary>
        public const string ToggleAction = "debug_toggle_case_panel";

        [Export] public CaseController Controller { get; set; }
        [Export] public bool StartVisible { get; set; } = true;
        [Export] public PackedScene RowScene { get; set; }

        [ExportGroup("View")]
        [Export] public Control Window { get; set; }
        [Export] public Label CaseTitleLabel { get; set; }
        [Export] public Label CaseIdLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Button StartCaseButton { get; set; }
        [Export] public Control ObjectiveSection { get; set; }
        [Export] public Label ObjectiveTitleLabel { get; set; }
        [Export] public Label ObjectiveTypeLabel { get; set; }
        [Export] public TextEdit ObjectiveDescription { get; set; }
        [Export] public Control ShardsSection { get; set; }
        [Export] public Container ShardRows { get; set; }
        [Export] public Control NpcsSection { get; set; }
        [Export] public Container NpcRows { get; set; }
        [Export] public Control EndingsSection { get; set; }
        [Export] public Container EndingRows { get; set; }
        [Export] public Control ProgressSection { get; set; }
        [Export] public Label ProgressLabel { get; set; }
        [Export] public Button CompleteObjectiveButton { get; set; }

        private CaseController _bound;
        private bool _refreshQueued;

        public override void _EnterTree()
        {
            Controller ??= CaseController.Active;
            if (StartCaseButton != null) StartCaseButton.Pressed += StartCase;
            if (CompleteObjectiveButton != null) CompleteObjectiveButton.Pressed += CompleteObjective;
            Bind();
            QueueRefresh();
        }

        public override void _Ready()
        {
            if (Window != null) Window.Visible = StartVisible;
        }

        public override void _ExitTree()
        {
            if (StartCaseButton != null && IsInstanceValid(StartCaseButton)) StartCaseButton.Pressed -= StartCase;
            if (CompleteObjectiveButton != null && IsInstanceValid(CompleteObjectiveButton))
                CompleteObjectiveButton.Pressed -= CompleteObjective;
            if (_bound == null || !IsInstanceValid(_bound)) return;
            _bound.CaseStarted -= OnCase;
            _bound.ObjectiveChanged -= OnObjective;
            _bound.ObjectiveCompleted -= OnObjective;
            _bound.ShardDiscovered -= OnAny;
            _bound.NpcInterrogated -= OnAny;
            _bound.EndingSelected -= OnEnding;
            _bound.CaseCompleted -= OnCase;
            _bound = null;
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent.IsActionPressed(ToggleAction) && Window != null)
                Window.Visible = !Window.Visible;
        }

        private void Bind()
        {
            if (Controller == null) return;
            _bound = Controller;
            _bound.CaseStarted += OnCase;
            _bound.ObjectiveChanged += OnObjective;
            _bound.ObjectiveCompleted += OnObjective;
            _bound.ShardDiscovered += OnAny;
            _bound.NpcInterrogated += OnAny;
            _bound.EndingSelected += OnEnding;
            _bound.CaseCompleted += OnCase;
        }

        private void OnCase(CaseData _) => QueueRefresh();
        private void OnObjective(CaseObjective _) => QueueRefresh();
        private void OnEnding(CaseEnding _) => QueueRefresh();
        private void OnAny(GodotObject _) => QueueRefresh();

        // Rows are rebuilt after the event, so a row's own button is never freed mid-press.
        private void QueueRefresh()
        {
            if (_refreshQueued) return;
            _refreshQueued = true;
            CallDeferred(MethodName.Refresh);
        }

        private void StartCase() => Controller?.StartCase();
        private void CompleteObjective() => Controller?.CompleteCurrentObjective();

        private void Refresh()
        {
            _refreshQueued = false;
            if (!IsInstanceValid(this) || Window == null) return;
            bool hasController = Controller != null && IsInstanceValid(Controller);
            var caseData = hasController ? Controller.CaseData : null;
            bool started = hasController && Controller.State.IsStarted;

            CaseTitleLabel.Text = caseData == null ? "No CaseData assigned." : caseData.Title;
            CaseIdLabel.Visible = caseData != null;
            if (caseData != null) CaseIdLabel.Text = $"ID: {caseData.CaseId} | Difficulty: {caseData.Difficulty}";
            StartCaseButton.Visible = caseData != null && !started;
            StatusLabel.Visible = caseData != null && started;
            if (started) StatusLabel.Text = Controller.State.IsCompleted ? "Status: Completed" : "Status: Running";

            ObjectiveSection.Visible = started;
            ShardsSection.Visible = started && caseData?.AvailableShards != null;
            NpcsSection.Visible = started && caseData?.Npcs != null;
            EndingsSection.Visible = started && caseData?.Endings != null;
            ProgressSection.Visible = started;
            if (!started) return;

            var state = Controller.State;
            var objective = state.CurrentObjective;
            ObjectiveTitleLabel.Text = $"{state.CurrentObjectiveIndex + 1}. {objective.Title}";
            ObjectiveTypeLabel.Text = objective.Type.ToString();
            ObjectiveDescription.Text = objective.Description ?? "";

            ClearRows(ShardRows);
            if (caseData.AvailableShards != null)
            foreach (var shard in caseData.AvailableShards)
            {
                if (shard == null) continue;
                bool discovered = state.HasDiscovered(shard);
                AddRow(ShardRows, discovered, $"{shard.AncestralWord} -> {shard.BajoDialecto}", "Discover",
                    () => Controller.DiscoverShard(shard));
            }

            ClearRows(NpcRows);
            if (caseData.Npcs != null)
            foreach (var npc in caseData.Npcs)
            {
                if (npc == null) continue;
                bool interrogated = state.HasInterrogated(npc);
                AddRow(NpcRows, interrogated, $"{npc.DisplayName} ({npc.Role})", "Interrogate",
                    () => Controller.MarkNpcInterrogated(npc));
            }

            ClearRows(EndingRows);
            for (int i = 0; i < (caseData.Endings?.Count ?? 0); i++)
            {
                int index = i;
                var ending = caseData.Endings[i];
                string endingId = ending?.EndingId;
                bool selected = state.SelectedEndingId == endingId;
                // Select stays enabled after picking, like Unity's panel.
                AddRow(EndingRows, selected, ending?.Title ?? "", "Select", () => Controller.SelectEnding(index),
                    alwaysEnabled: true);
            }

            ProgressLabel.Text =
                $"Discovered shards: {state.DiscoveredShardIds.Count}\n" +
                $"Completed objectives: {state.CompletedObjectiveIds.Count}\n" +
                $"Interrogated NPCs: {state.InterrogatedNpcIds.Count}\n" +
                $"Selected ending: {(state.SelectedEndingId == "" ? "(none)" : state.SelectedEndingId)}";
            CompleteObjectiveButton.Disabled = state.IsCompleted;
        }

        private static void ClearRows(Container rows)
        {
            foreach (var child in rows.GetChildren())
            {
                rows.RemoveChild(child);
                child.QueueFree();
            }
        }

        private void AddRow(Container rows, bool done, string text, string action, Action onPressed,
            bool alwaysEnabled = false)
        {
            if (RowScene == null) return;
            var row = RowScene.Instantiate<Control>();
            rows.AddChild(row);
            row.GetNode<Label>("Check").Text = done ? "[x]" : "[ ]";
            row.GetNode<Label>("Text").Text = text;
            var button = row.GetNode<Button>("Action");
            button.Text = action;
            button.Disabled = done && !alwaysEnabled;
            button.Pressed += () => onPressed();
        }
    }
}
