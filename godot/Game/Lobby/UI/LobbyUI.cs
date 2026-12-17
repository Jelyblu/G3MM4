using System.Collections.Generic;
using G3MM4.Game.Cases;
using G3MM4.Lobby;
using Godot;
using G3MM4.Game.Shared;
using G3MM4.Game.ModelDownload.UI;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// UI controller of the Lobby scene: lists the registry's cases, shows the selected case's file
    /// and the global stats, and wires the enter button to <see cref="LobbyController.EnterCase"/>.
    /// Lives on the Lobby canvas, so it is rebuilt with the scene while the controller persists.
    /// </summary>
    [GlobalClass]
    public partial class LobbyUI : Control
    {
        [ExportGroup("Case list")]
        /// <summary>Container the case cards are added to (a VBoxContainer).</summary>
        [Export] public Container CaseListContainer { get; set; }
        /// <summary>res://Scenes/UI/Lobby/CaseSelectionButton.tscn (Unity's prefab).</summary>
        [Export] public PackedScene CaseButtonScene { get; set; }

        [ExportGroup("Case file")]
        [Export] public LobbyCaseFileView CaseFile { get; set; }
        [Export] public BaseButton EnterButton { get; set; }
        /// <summary>Optional fade to black before the case scene loads.</summary>
        [Export] public LobbyEnterTransition Transition { get; set; }

        [ExportGroup("Stats")]
        [Export] public LobbyStatsPanel StatsPanel { get; set; }

        /// <summary>First-launch model download; on the phone it refuses a case until the model is installed.</summary>
        [ExportGroup("Model")]
        [Export] public ModelDownloadPanel ModelGate { get; set; }

        private LobbyController _controller;
        private CaseData _selected;
        private readonly List<CaseSelectionButton> _spawned = new List<CaseSelectionButton>();

        private bool _bound;
        private bool _built;

        // Unity bound in OnEnable; events follow the tree so a reparented canvas keeps working.
        public override void _EnterTree()
        {
            Subscribe();
            if (_bound && _built) HandleStateChanged(_controller.State);
        }

        public override void _Ready()
        {
            // The autoload is normally there; Unity waited a frame at a time for it, and so do we.
            if (!_bound) { SetProcess(true); return; }
            SetProcess(false);
            Build();
        }

        public override void _Process(double delta)
        {
            Subscribe();
            if (!_bound) return;
            SetProcess(false);
            Build();
        }

        public override void _ExitTree()
        {
            if (!_bound) return;
            _bound = false;
            if (EnterButton != null && IsInstanceValid(EnterButton)) EnterButton.Pressed -= OnEnterCaseClicked;
            if (_controller != null && IsInstanceValid(_controller)) _controller.StateChanged -= HandleStateChanged;
            foreach (var b in _spawned) if (b != null && IsInstanceValid(b)) b.SelectionRequested -= HandleCaseSelected;
        }

        private void Subscribe()
        {
            if (_bound) return;
            _controller = LobbyController.Resolve(this);
            if (_controller == null) return;
            _bound = true;
            if (EnterButton != null) EnterButton.Pressed += OnEnterCaseClicked;
            _controller.StateChanged += HandleStateChanged;
            foreach (var b in _spawned) if (b != null && IsInstanceValid(b)) b.SelectionRequested += HandleCaseSelected;
        }

        // One-time setup: the cards are instanced once, not on every re-entry.
        private void Build()
        {
            if (_built) return;
            _built = true;
            RebuildCaseList();
            HandleStateChanged(_controller.State);
        }

        // ── Wiring ───────────────────────────────────────────────────────

        private void RebuildCaseList()
        {
            if (CaseListContainer == null || CaseButtonScene == null || _controller.Registry == null) return;

            foreach (var child in NodeChildren.Of(CaseListContainer)) child.QueueFree();
            _spawned.Clear();

            foreach (var entry in _controller.Registry.Cases)
            {
                if (entry?.CaseData == null) continue;
                var button = CaseButtonScene.Instantiate<CaseSelectionButton>();
                CaseListContainer.AddChild(button);
                button.SelectionRequested += HandleCaseSelected;
                _spawned.Add(button);
            }
            RefreshCaseButtons();

            if (_selected == null)
            {
                foreach (var entry in _controller.Registry.Cases)
                    if (entry?.CaseData != null) { HandleCaseSelected(entry.CaseData); break; }
            }
        }

        private void RefreshCaseButtons()
        {
            if (_controller.Registry == null) return;
            int i = 0;
            foreach (var entry in _controller.Registry.Cases)
            {
                if (entry?.CaseData == null || i >= _spawned.Count) continue;
                _spawned[i].Bind(new CaseSelectionButton.State
                {
                    Case = entry.CaseData,
                    Availability = _controller.EvaluateAvailability(entry.CaseData),
                    EndingId = _controller.EndingFor(entry.CaseData),
                    MissingPrerequisites = _controller.DescribeMissingPrerequisites(entry.CaseData),
                    IsSelected = _selected != null && entry.CaseData == _selected
                });
                i++;
            }
        }

        private void HandleCaseSelected(CaseData caseData)
        {
            _selected = caseData;
            RefreshCaseButtons();
            RefreshBriefing();
        }

        private void RefreshBriefing()
        {
            if (CaseFile == null) return;
            if (_selected == null) { CaseFile.ShowEmpty(); return; }
            CaseFile.Show(_selected, _controller.EvaluateAvailability(_selected),
                _controller.DescribeMissingPrerequisites(_selected), _controller.EndingFor(_selected));
        }

        private void HandleStateChanged(LobbyState state)
        {
            if (!IsInstanceValid(this)) return;
            RefreshCaseButtons();
            RefreshBriefing();
            StatsPanel?.Render(state);
        }

        private void OnEnterCaseClicked()
        {
            if (_selected == null) return;
            if (RequiredWire.Check(this, ModelGate, nameof(ModelGate)) && !ModelGate.AllowsEnteringCase()) return;
            var target = _selected;
            var controller = _controller;
            if (Transition == null) { controller.EnterCase(target); return; }
            var transition = Transition;
            transition.Play(target.Title, () =>
            {
                if (!controller.EnterCase(target) && IsInstanceValid(transition)) transition.Cancel();
            });
        }
    }
}
