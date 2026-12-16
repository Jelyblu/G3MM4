using G3MM4.Cases;
using G3MM4.Game.Reconstruction;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>Stores one <see cref="CaseObjective"/> inside a <see cref="CaseData"/>.</summary>
    [GlobalClass]
    public partial class CaseObjectiveData : Resource
    {
        [Export] public string ObjectiveId { get; set; } = "";
        [Export] public CaseObjectiveType Type { get; set; }
        [Export] public string Title { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
        /// <summary>Only for ReconstructScene objectives: the puzzle the simulation panel opens.</summary>
        [Export] public ReconstructionPuzzle ReconstructionPuzzle { get; set; }

        public CaseObjective ToObjective() =>
            new CaseObjective(ObjectiveId, Type, Title, Description, ReconstructionPuzzle);
    }
}
