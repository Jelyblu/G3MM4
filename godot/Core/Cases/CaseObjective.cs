using G3MM4.Reconstruction;

namespace G3MM4.Cases
{
    /// <summary>One step of a case. A plain value; the <c>CaseObjectiveData</c> resource stores one.</summary>
    public readonly struct CaseObjective
    {
        public CaseObjective(string objectiveId, CaseObjectiveType type, string title, string description,
            IReconstructionPuzzle reconstructionPuzzle = null)
        {
            ObjectiveId = objectiveId;
            Type = type;
            Title = title;
            Description = description;
            ReconstructionPuzzle = reconstructionPuzzle;
        }

        public string ObjectiveId { get; }
        public CaseObjectiveType Type { get; }
        public string Title { get; }
        public string Description { get; }
        /// <summary>Only for ReconstructScene objectives: the puzzle the simulation panel opens.</summary>
        public IReconstructionPuzzle ReconstructionPuzzle { get; }
    }
}
