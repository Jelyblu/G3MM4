using G3MM4.Game.Inference;
using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// In-world "the model is thinking" line: pulsing signal bars, a caption and an animated
    /// ellipsis (res://Scenes/UI/ThinkingIndicator.tscn). Shown while a text waits on the LLM and
    /// hidden on the first token or the result, so a slow Gemma never leaves an empty box.
    /// The caption is G3MM4's own Spanish UI, so the scene root is in <c>player_language</c>.
    /// On the phone, while the shared model is still loading or its load failed, the caption says
    /// so instead (<see cref="OnDeviceModel.WaitingCaption"/>): the wait is the load, not Gemma thinking.
    /// </summary>
    [GlobalClass]
    public partial class ThinkingIndicator : HBoxContainer
    {
        /// <summary>What G3MM4 says it is waiting for. <c>{NAME}</c> is replaced by the subject passed to <see cref="ShowWaiting"/>.</summary>
        [Export(PropertyHint.MultilineText)] public string Caption { get; set; } = "Procesando";
        [Export] public Label CaptionLabel { get; set; }
        [Export] public AnimationPlayer Pulse { get; set; }
        [Export] public StringName PulseAnimation { get; set; } = "receiving";

        private const double ModelCheckSeconds = 0.25;
        private string _subject;
        private double _sinceModelCheck;

        public override void _EnterTree() => Resized += FitCaption;

        public override void _ExitTree() => Resized -= FitCaption;

        public override void _Ready()
        {
            RequiredWire.Check(this, CaptionLabel, nameof(CaptionLabel));
            RequiredWire.Check(this, Pulse, nameof(Pulse));
            SetProcess(Visible);
        }

        public void ShowWaiting(string subject = null)
        {
            _subject = subject;
            Visible = true;
            UpdateCaption();
            if (Pulse != null && IsInstanceValid(Pulse)) Pulse.Play(PulseAnimation);
            SetProcess(true);
        }

        public void HideWaiting()
        {
            Visible = false;
            SetProcess(false);
            if (Pulse != null && IsInstanceValid(Pulse)) Pulse.Stop();
        }

        /// <summary>The caption on screen now (the check scene reads it).</summary>
        public string ShownCaption => CaptionLabel != null && IsInstanceValid(CaptionLabel) ? CaptionLabel.Text : "";

        public override void _Process(double delta)
        {
            if ((_sinceModelCheck += delta) < ModelCheckSeconds) return;
            _sinceModelCheck = 0;
            UpdateCaption();
        }

        private void UpdateCaption()
        {
            if (CaptionLabel == null || !IsInstanceValid(CaptionLabel)) return;
            string text = OnDeviceModel.Resolve(this)?.WaitingCaption()
                ?? (Caption ?? string.Empty).Replace("{NAME}", _subject ?? string.Empty);
            if (CaptionLabel.Text == text) return;
            CaptionLabel.Text = text;
            FitCaption();
        }

        /// <summary>
        /// The caption keeps its text width, so the dots follow the last word, but never more than the row
        /// has room for: a long caption or NPC name ends in an ellipsis instead of running out of its box.
        /// </summary>
        private void FitCaption()
        {
            if (CaptionLabel == null || !IsInstanceValid(CaptionLabel)) return;
            Font font = CaptionLabel.GetThemeFont("font");
            int fontSize = CaptionLabel.GetThemeFontSize("font_size");
            float textWidth = font.GetStringSize(CaptionLabel.Text, HorizontalAlignment.Left, -1, fontSize).X;
            float others = 0f;
            int count = 0;
            foreach (Node child in NodeChildren.Of(this))
            {
                if (child is not Control control || !control.Visible) continue;
                count++;
                if (control != CaptionLabel) others += control.GetCombinedMinimumSize().X;
            }
            float room = Size.X - others - GetThemeConstant("separation") * Mathf.Max(0, count - 1);
            CaptionLabel.CustomMinimumSize = new Vector2(Mathf.Clamp(textWidth, 0f, Mathf.Max(0f, room)), 0f);
        }

        /// <summary>Null- and freed-safe hide for owners that are plain classes or outlive the scene.</summary>
        public static void HideIfAlive(ThinkingIndicator indicator)
        {
            if (indicator != null && IsInstanceValid(indicator)) indicator.HideWaiting();
        }
    }
}
