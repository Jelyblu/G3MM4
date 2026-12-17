using G3MM4.Game.ModelDownload.Data;
using Godot;

namespace G3MM4.Game.ModelDownload.UI
{
    /// <summary>Designer settings and the scene's nodes, wired in ModelDownloadPanel.tscn.</summary>
    public partial class ModelDownloadPanel
    {
        [ExportGroup("Data")]
        [Export] public ModelDownloadConfig Config { get; set; }
        [Export] public ModelDownloadTexts Texts { get; set; }

        /// <summary>Debug only: run the whole flow off the phone, saving under <see cref="DesktopDir"/>.</summary>
        [ExportGroup("Debug")]
        [Export] public bool ForceOnDesktop { get; set; }
        [Export] public string DesktopDir { get; set; } = "user://model_download_debug";

        [ExportGroup("Nodes")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label MessageLabel { get; set; }
        [Export] public Label DetailLabel { get; set; }
        [Export] public Control ProgressGroup { get; set; }
        [Export] public ProgressBar Bar { get; set; }
        [Export] public Label PercentLabel { get; set; }
        [Export] public Label AmountLabel { get; set; }
        [Export] public Label SpeedLabel { get; set; }
        [Export] public Label TimeLeftLabel { get; set; }
        [Export] public BaseButton PrimaryButton { get; set; }
        [Export] public Label PrimaryLabel { get; set; }
        [Export] public BaseButton SecondaryButton { get; set; }
        [Export] public Label SecondaryLabel { get; set; }
    }
}
