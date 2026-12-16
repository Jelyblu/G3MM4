using G3MM4.Game.Translation.UI;
using Godot;

namespace G3MM4.Game.Reconstruction.UI
{
    /// <summary>Inspector fields of the reconstruction panel, kept apart from its puzzle flow.</summary>
    public partial class ReconstructionGameUI
    {
        [ExportGroup("Puzzle")]
        /// <summary>Puzzle loaded on ready when the panel is used standalone. Case binders call Open() instead.</summary>
        [Export] public ReconstructionPuzzle Puzzle { get; set; }
        [Export] public bool OpenOnStart { get; set; }
        /// <summary>0 = new shuffle every time. Any other value gives the same bank every time.</summary>
        [Export] public int ShuffleSeed { get; set; }

        [ExportGroup("Panel")]
        [Export] public Control PanelRoot { get; set; }
        [Export] public StringName CloseAction { get; set; } = "ui_cancel";

        [ExportGroup("UI References")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label InstructionLabel { get; set; }
        [Export] public Label SimulationLabel { get; set; }
        [Export] public Label VerdictLabel { get; set; }
        [Export] public WordDropZone AnswerZone { get; set; }
        [Export] public WordDropZone BankZone { get; set; }
        [Export] public Button CheckButton { get; set; }
        [Export] public Button RetryButton { get; set; }
        [Export] public Button CloseButton { get; set; }
        [Export] public PackedScene WordTileScene { get; set; }

        [ExportGroup("Tracer")]
        [Export] public ProgressBar TracerBar { get; set; }
        [Export] public Color TimerSafeColor { get; set; } = new(0f, 1f, 1f);
        [Export] public Color TimerDangerColor { get; set; } = new(1f, 0f, 0f);
    }
}
