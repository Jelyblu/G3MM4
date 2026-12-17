using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Data
{
    /// <summary>
    /// What G3MM4 says while the on-device model loads, in its own language (Spanish) and in the
    /// world's terms: the model is the link Marius talks through. Placeholders: {BACKEND} (GPU or
    /// CPU), {TIME} (elapsed m:ss), {MINUTES} (the timeout), {ERROR} (the reason of a failure).
    /// </summary>
    [GlobalClass]
    public partial class ModelLoadTexts : Resource, IModelLoadTexts
    {
        [ExportGroup("Status")]
        [Export] public string Title { get; set; } = "";
        [Export] public string Searching { get; set; } = "";
        [Export] public string StartingEngine { get; set; } = "";
        [Export] public string LoadingModel { get; set; } = "";
        [Export] public string Ready { get; set; } = "";
        [Export] public string Failed { get; set; } = "";
        [Export] public string TimedOut { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string TimedOutGpu { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Held { get; set; } = "";
        [Export] public string NotInstalled { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string LoadingHint { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string FallbackNote { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string FailedHint { get; set; } = "";

        [ExportGroup("Lines that wait on the LLM")]
        [Export] public string WaitingWhileLoading { get; set; } = "";
        [Export] public string WaitingAfterFailure { get; set; } = "";
        [Export] public string WaitingNotInstalled { get; set; } = "";

        [ExportGroup("Backend notices")]
        /// <summary>GPU is off on this phone; {ERROR} is why (a crash, an error, a hang).</summary>
        [Export(PropertyHint.MultilineText)] public string GpuOff { get; set; } = "";
        /// <summary>A GPU reply failed, so the game reloads on CPU by itself.</summary>
        [Export(PropertyHint.MultilineText)] public string MovedToCpu { get; set; } = "";
        /// <summary>The player switched while a GPU load hangs: it takes effect at the next launch.</summary>
        [Export(PropertyHint.MultilineText)] public string RestartForCpu { get; set; } = "";

        [ExportGroup("Buttons")]
        [Export] public string Retry { get; set; } = "";
        [Export] public string Share { get; set; } = "";
        [Export] public string Copy { get; set; } = "";
        [Export] public string UseCpu { get; set; } = "";
        [Export] public string TryGpu { get; set; } = "";
        [Export] public string Copied { get; set; } = "";
        [Export] public string Shared { get; set; } = "";
        [Export] public string ShareTitle { get; set; } = "";
    }
}
