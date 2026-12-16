using System.Collections.Generic;
using System.Linq;
using G3MM4.Game.Shards;
using G3MM4.Reconstruction;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Reconstruction
{
    /// <summary>
    /// One "Modo Simulación" puzzle (GDD §5.3). A new reconstruction is a new
    /// resource, never a code branch.
    /// </summary>
    [GlobalClass]
    public partial class ReconstructionPuzzle : Resource, IReconstructionPuzzle
    {
        [ExportGroup("Identity")]
        [Export] public string PuzzleId { get; set; } = "";
        /// <summary>Internal G3MM4 UI title (Spanish).</summary>
        [Export] public string Title { get; set; } = "Reconstrucción de escena";
        /// <summary>What G3MM4 tells the player to do (Spanish, internal UI).</summary>
        [Export(PropertyHint.MultilineText)] public string Instruction { get; set; } =
            "Ordena las palabras para que la simulación reproduzca lo que pasó.";

        [ExportGroup("Language")]
        /// <summary>The English sentence the hologram needs. Its words become the tiles.</summary>
        [Export] public string TargetSentence { get; set; } = "";
        [Export] public string[] AcceptedVariants { get; set; } = System.Array.Empty<string>();
        /// <summary>Planted 'virus' words that do not belong in the sentence.</summary>
        [Export] public string[] TrapWords { get; set; } = System.Array.Empty<string>();
        /// <summary>Keep the first word's capital (names like 'Solace'); otherwise it is lowercased.</summary>
        [Export] public bool KeepFirstWordCase { get; set; }
        [Export] public string GrammarTag { get; set; } = "";

        [ExportGroup("Pressure")]
        /// <summary>Seconds before the scene degrades. 0 = no timer.</summary>
        [Export(PropertyHint.Range, "0,600,0.1,or_greater")] public float TimeLimitSeconds { get; set; } = 60f;
        /// <summary>Failed checks allowed before the simulation collapses. 0 = unlimited.</summary>
        [Export(PropertyHint.Range, "0,20,1,or_greater")] public int MaxAttempts { get; set; } = 3;

        [ExportGroup("Narrative")]
        [Export(PropertyHint.MultilineText)] public string SuccessText { get; set; } = "";
        [Export] public Godot.Collections.Array<RuneShard> RelatedShards { get; set; } = new();

        IReadOnlyList<string> IReconstructionPuzzle.AcceptedVariants => AcceptedVariants;
        IReadOnlyList<string> IReconstructionPuzzle.TrapWords => TrapWords;
        IReadOnlyList<IRuneShard> IReconstructionPuzzle.RelatedShards =>
            RelatedShards?.ToArray() ?? System.Array.Empty<RuneShard>();

        public string[] AcceptedSentences() => ReconstructionSentences.Accepted(TargetSentence, AcceptedVariants);
    }
}
