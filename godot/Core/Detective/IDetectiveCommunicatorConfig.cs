using System.Collections.Generic;

namespace G3MM4.Detective
{
    /// <summary>
    /// Tunables for the detective communicator: hints per case, Marius'
    /// persona, the canned lines shown without the LLM and the quick-question
    /// buttons. One shared resource for every case.
    /// </summary>
    public interface IDetectiveCommunicatorConfig
    {
        /// <summary>Never negative.</summary>
        int HintsPerCase { get; }
        /// <summary>Never blank: falls back to <see cref="DetectiveCommunicatorDefaults.Persona"/>.</summary>
        string Persona { get; }
        string OutOfHintsLine { get; }
        string OfflineLine { get; }
        string BusyLine { get; }
        IReadOnlyList<DetectiveQuickQuestion> QuickQuestions { get; }
    }
}
