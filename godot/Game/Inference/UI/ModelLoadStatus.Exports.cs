using Godot;

namespace G3MM4.Game.Inference.UI
{
    /// <summary>Designer settings and the scene's nodes, wired in ModelLoadStatus.tscn.</summary>
    public partial class ModelLoadStatus
    {
        /// <summary>The Lobby keeps the "ready" card (with its timings and COMPARTIR); a case hides it after a moment.</summary>
        [ExportGroup("Behaviour")]
        [Export] public bool StayWhenReady { get; set; }
        [Export] public double ReadyLingerSeconds { get; set; } = 4.0;
        [Export] public double FeedbackSeconds { get; set; } = 3.0;
        [Export] public Color FailureColor { get; set; } = new Color(1f, 0.55f, 0.5f);
        [Export] public Color StageColor { get; set; } = Colors.White;

        [ExportGroup("Nodes")]
        [Export] public Control Card { get; set; }
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label ElapsedLabel { get; set; }
        [Export] public Label StageLabel { get; set; }
        [Export] public Label DetailLabel { get; set; }
        [Export] public Label FeedbackLabel { get; set; }
        [Export] public BaseButton RetryButton { get; set; }
        [Export] public Label RetryLabel { get; set; }
        [Export] public BaseButton BackendButton { get; set; }
        [Export] public Label BackendLabel { get; set; }
        [Export] public BaseButton ShareButton { get; set; }
        [Export] public Label ShareLabel { get; set; }
        [Export] public BaseButton CopyButton { get; set; }
        [Export] public Label CopyLabel { get; set; }
    }
}
