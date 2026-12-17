using Godot;

namespace G3MM4.Game.ModelDownload.Data
{
    /// <summary>
    /// What the download panel says, in G3MM4's own language (Spanish) and in the world's terms:
    /// the model is the link Marius talks through. Placeholders in braces are filled by the panel:
    /// {SIZE}, {FREE}, {NEED}, {ATTEMPT}, {SECONDS}, {ERROR}; the time-left words use {TIME},
    /// {M} (minutes), {H} (hours) and {MM} (two-digit minutes).
    /// </summary>
    [GlobalClass]
    public partial class ModelDownloadTexts : Resource
    {
        [ExportGroup("Screens")]
        [Export] public string Title { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Confirm { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string ConfirmDetail { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Gate { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string NoSpace { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Transfer { get; set; } = "";
        [Export] public string Connecting { get; set; } = "";
        [Export] public string Retrying { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Paused { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Verifying { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Done { get; set; } = "";

        [ExportGroup("Failures")]
        [Export(PropertyHint.MultilineText)] public string HashMismatch { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Network { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Server { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Storage { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Unexpected { get; set; } = "";

        [ExportGroup("Time left")]
        [Export] public string TimeLeft { get; set; } = "{TIME}";
        [Export] public string TimeUnknown { get; set; } = "";
        [Export] public string TimeUnderMinute { get; set; } = "";
        [Export] public string TimeMinutes { get; set; } = "{M}";
        [Export] public string TimeHours { get; set; } = "{H}:{MM}";

        public G3MM4.ModelDownload.TimeLeftWords TimeWords => new G3MM4.ModelDownload.TimeLeftWords
        {
            Unknown = TimeUnknown,
            UnderMinute = TimeUnderMinute,
            Minutes = TimeMinutes,
            Hours = TimeHours
        };

        [ExportGroup("Buttons")]
        [Export] public string Download { get; set; } = "DESCARGAR";
        [Export] public string Later { get; set; } = "MÁS TARDE";
        [Export] public string Pause { get; set; } = "PAUSAR";
        [Export] public string Cancel { get; set; } = "CANCELAR";
        [Export] public string Resume { get; set; } = "REANUDAR";
        [Export] public string Retry { get; set; } = "REINTENTAR";
        [Export] public string CheckAgain { get; set; } = "REVISAR";
        [Export] public string Continue { get; set; } = "CONTINUAR";
    }
}
