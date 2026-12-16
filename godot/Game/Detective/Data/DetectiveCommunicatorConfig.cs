using System.Collections.Generic;
using System.Linq;
using G3MM4.Detective;
using Godot;

namespace G3MM4.Game.Detective
{
    /// <summary>
    /// Tunables for the detective communicator: hints per case, Marius'
    /// persona, the canned lines shown without the LLM and the quick-question
    /// buttons. One shared resource for every case.
    /// </summary>
    [GlobalClass]
    public partial class DetectiveCommunicatorConfig : Resource, IDetectiveCommunicatorConfig
    {
        [ExportGroup("Budget")]
        /// <summary>Questions the player can ask per case. The briefing summary is free.</summary>
        [Export(PropertyHint.Range, "0,20,1,or_greater")] public int HintsPerCaseRaw { get; set; } = DetectiveCommunicatorDefaults.HintsPerCase;

        [ExportGroup("Persona (English, sent to the LLM)")]
        [Export(PropertyHint.MultilineText)] public string PersonaRaw { get; set; } = DetectiveCommunicatorDefaults.Persona;

        [ExportGroup("Local lines (Spanish, shown without the LLM)")]
        [Export] public string OutOfHintsLine { get; set; } = DetectiveCommunicatorDefaults.OutOfHintsLine;
        [Export] public string OfflineLine { get; set; } = DetectiveCommunicatorDefaults.OfflineLine;
        [Export] public string BusyLine { get; set; } = DetectiveCommunicatorDefaults.BusyLine;

        [ExportGroup("Quick questions")]
        [Export] public Godot.Collections.Array<DetectiveQuickQuestionData> QuickQuestions { get; set; } = new();

        public int HintsPerCase => DetectiveCommunicatorDefaults.ClampHints(HintsPerCaseRaw);
        public string Persona => DetectiveCommunicatorDefaults.PersonaOrDefault(PersonaRaw);

        IReadOnlyList<DetectiveQuickQuestion> IDetectiveCommunicatorConfig.QuickQuestions =>
            QuickQuestions?.Select(q => q != null ? q.ToQuestion() : default).ToArray()
            ?? System.Array.Empty<DetectiveQuickQuestion>();
    }
}
