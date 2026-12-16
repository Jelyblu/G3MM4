using System.Collections.Generic;
using G3MM4.Shards;

namespace G3MM4.Reconstruction
{
    /// <summary>
    /// One "Modo Simulación" puzzle (GDD §5.3): the player rebuilds an English
    /// sentence from scanned words so the crime hologram can replay it.
    /// Implemented by the <c>ReconstructionPuzzle</c> resource.
    /// </summary>
    public interface IReconstructionPuzzle
    {
        string PuzzleId { get; }
        /// <summary>Internal G3MM4 UI title (Spanish).</summary>
        string Title { get; }
        string Instruction { get; }
        string TargetSentence { get; }
        IReadOnlyList<string> AcceptedVariants { get; }
        IReadOnlyList<string> TrapWords { get; }
        bool KeepFirstWordCase { get; }
        string GrammarTag { get; }
        /// <summary>0 = no timer.</summary>
        float TimeLimitSeconds { get; }
        /// <summary>0 = unlimited.</summary>
        int MaxAttempts { get; }
        string SuccessText { get; }
        IReadOnlyList<IRuneShard> RelatedShards { get; }

        /// <summary>See <see cref="ReconstructionSentences.Accepted"/>.</summary>
        string[] AcceptedSentences();
    }
}
