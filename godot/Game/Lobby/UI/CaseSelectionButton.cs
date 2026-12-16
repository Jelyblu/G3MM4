using System;
using G3MM4.Game.Cases;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// One card of the Lobby case list (res://Scenes/UI/Lobby/CaseSelectionButton.tscn). It only
    /// knows how to show one case's state, set by <see cref="LobbyUI"/> through <see cref="Bind"/>,
    /// and how to ask for that case to be selected.
    /// </summary>
    [GlobalClass]
    public partial class CaseSelectionButton : Button
    {
        public struct State
        {
            public CaseData Case;
            public CaseAvailability Availability;
            public string EndingId;
            public string MissingPrerequisites;
            public bool IsSelected;
        }

        [ExportGroup("References")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Control LockIcon { get; set; }
        [Export] public Control CompletedIcon { get; set; }
        [Export] public Control SelectedHighlight { get; set; }
        /// <summary>The card's plate: Unity's root Image, dimmed for a locked case.</summary>
        [Export] public CanvasItem Plate { get; set; }

        [ExportGroup("Colors")]
        [Export] public Color LockedTint { get; set; } = new(0.4f, 0.4f, 0.45f, 1f);
        [Export] public Color AvailableTint { get; set; } = new(0.9f, 0.95f, 1f, 1f);
        [Export] public Color CompletedTint { get; set; } = new(0.4f, 0.9f, 0.6f, 1f);

        public event Action<CaseData> SelectionRequested;

        private CaseData _case;

        public override void _EnterTree() => Pressed += OnClick;
        public override void _ExitTree() => Pressed -= OnClick;

        public void Bind(State state)
        {
            _case = state.Case;
            if (_case == null) return;

            bool locked = state.Availability == CaseAvailability.Locked;
            bool completed = state.Availability == CaseAvailability.Completed;

            if (TitleLabel != null) TitleLabel.Text = locked ? LobbyCaseFileText.LockedCardTitle : _case.Title;
            if (StatusLabel != null) StatusLabel.Text = LobbyCaseFileText.CardStatus(state.Availability, state.EndingId);

            Color tint = locked ? LockedTint : completed ? CompletedTint : AvailableTint;
            TitleLabel?.AddThemeColorOverride("font_color", tint);

            // A locked card is still clickable (teaser), so it reads as dormant through a dimmed plate.
            // Through the tint, so hover and press multiply the dim as Unity's Image.color does.
            Shared.UI.ButtonColorTint.SetImageColor(Plate, locked ? new Color(0.55f, 0.55f, 0.65f, 1f) : Colors.White);
            if (LockIcon != null) LockIcon.Visible = locked;
            if (CompletedIcon != null) CompletedIcon.Visible = completed;
            if (SelectedHighlight != null) SelectedHighlight.Visible = state.IsSelected;

            // Locked cases stay selectable so the case file can show their teaser.
            Disabled = false;
        }

        private void OnClick()
        {
            if (_case != null) SelectionRequested?.Invoke(_case);
        }
    }
}
