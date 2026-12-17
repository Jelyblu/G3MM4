using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// In-world "the model is thinking" line: pulsing signal bars, a caption and an animated
    /// ellipsis (res://Scenes/UI/ThinkingIndicator.tscn). Shown while a text waits on the LLM and
    /// hidden on the first token or the result, so a slow Gemma never leaves an empty box.
    /// The caption is G3MM4's own Spanish UI, so the scene root is in <c>player_language</c>.
    /// </summary>
    [GlobalClass]
    public partial class ThinkingIndicator : HBoxContainer
    {
        /// <summary>What G3MM4 says it is waiting for. <c>{NAME}</c> is replaced by the subject passed to <see cref="ShowWaiting"/>.</summary>
        [Export(PropertyHint.MultilineText)] public string Caption { get; set; } = "Procesando";
        [Export] public Label CaptionLabel { get; set; }
        [Export] public AnimationPlayer Pulse { get; set; }
        [Export] public StringName PulseAnimation { get; set; } = "receiving";

        public override void _Ready()
        {
            RequiredWire.Check(this, CaptionLabel, nameof(CaptionLabel));
            RequiredWire.Check(this, Pulse, nameof(Pulse));
            if (!Visible) Pulse?.Stop();
        }

        public void ShowWaiting(string subject = null)
        {
            if (CaptionLabel != null && IsInstanceValid(CaptionLabel))
                CaptionLabel.Text = (Caption ?? string.Empty).Replace("{NAME}", subject ?? string.Empty);
            Visible = true;
            if (Pulse != null && IsInstanceValid(Pulse)) Pulse.Play(PulseAnimation);
        }

        public void HideWaiting()
        {
            Visible = false;
            if (Pulse != null && IsInstanceValid(Pulse)) Pulse.Stop();
        }

        /// <summary>Null- and freed-safe hide for owners that are plain classes or outlive the scene.</summary>
        public static void HideIfAlive(ThinkingIndicator indicator)
        {
            if (indicator != null && IsInstanceValid(indicator)) indicator.HideWaiting();
        }
    }
}
