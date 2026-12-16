using UnityEngine;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Reconstruction.Data;

namespace G3MM4.Gameplay.Cases.Data
{
    public enum CaseDifficulty
    {
        Tutorial,
        Easy,
        Medium,
        Hard
    }

    public enum CaseObjectiveType
    {
        Briefing,
        ScanShard,
        InterrogateNpc,
        ReconstructScene,
        MakeDecision,
        Report
    }

    [System.Serializable]
    public struct CaseObjective
    {
        [SerializeField] private string _objectiveId;
        [SerializeField] private CaseObjectiveType _type;
        [SerializeField] private string _title;

        [TextArea(2, 4)]
        [SerializeField] private string _description;

        [Tooltip("Only for ReconstructScene objectives: the puzzle the simulation panel opens.")]
        [SerializeField] private ReconstructionPuzzle _reconstructionPuzzle;

        public string ObjectiveId => _objectiveId;
        public CaseObjectiveType Type => _type;
        public string Title => _title;
        public string Description => _description;
        public ReconstructionPuzzle ReconstructionPuzzle => _reconstructionPuzzle;
    }

    [System.Serializable]
    public struct CaseEnding
    {
        [SerializeField] private string _endingId;
        [SerializeField] private string _title;

        [TextArea(2, 6)]
        [SerializeField] private string _summary;

        public string EndingId => _endingId;
        public string Title => _title;
        public string Summary => _summary;
    }

    /// <summary>
    /// Editable case definition. This is the future entry point for a complete mission flow.
    /// </summary>
    [CreateAssetMenu(fileName = "CaseData", menuName = "G3MM4/Data/Case Data")]
    public class CaseData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _caseId;
        [SerializeField] private string _title;
        [SerializeField] private CaseDifficulty _difficulty = CaseDifficulty.Tutorial;
        [SerializeField] private string _locationId;
        [SerializeField] private string _factionTag;

        [Header("Narrative")]
        [TextArea(3, 8)]
        [SerializeField] private string _briefing;

        [Tooltip("Briefing as Marius tells it through G3MM4's communicator (GDD §3: internal UI in Spanish). Used when the model is offline. Empty = the English briefing.")]
        [TextArea(3, 8)]
        [SerializeField] private string _briefingSpanish;

        [TextArea(3, 8)]
        [SerializeField] private string _truth;

        [Header("Progression")]
        [Tooltip("Other CaseData assets that must be completed before this one becomes available in the Lobby. Empty = available from the start.")]
        [SerializeField] private CaseData[] _prerequisites;

        [Tooltip("Scene name (or asset path) loaded when the player enters this case from the Lobby. Leave empty to fall back to LobbyController's format.")]
        [SerializeField] private string _worldSceneName;

        [Header("Gameplay Data")]
        [SerializeField] private RuneShard[] _availableShards;
        [SerializeField] private RuneShard[] _requiredShards;
        [SerializeField] private NPCProfile[] _npcs;
        [SerializeField] private CaseObjective[] _objectives;
        [SerializeField] private CaseEnding[] _endings;

        [Tooltip("Wide illustration shown in the Lobby case file (about 3.4:1). Optional.")]
        [SerializeField] private Sprite _coverArt;

        [Tooltip("Hook shown in the Lobby while the case is locked. No spoilers: it sells the case, not its truth.")]
        [TextArea(2, 4)]
        [SerializeField] private string _lockedTeaser;

        public string CaseId => _caseId;
        public string Title => _title;
        public CaseDifficulty Difficulty => _difficulty;
        public string LocationId => _locationId;
        public string FactionTag => _factionTag;
        public string Briefing => _briefing;
        public string BriefingSpanish => _briefingSpanish;
        /// <summary>Spanish briefing when there is one, otherwise the English one.</summary>
        public string BriefingForCommunicator =>
            !string.IsNullOrWhiteSpace(_briefingSpanish) ? _briefingSpanish : (_briefing ?? string.Empty);
        public string Truth => _truth;
        public CaseData[] Prerequisites => _prerequisites;
        public string WorldSceneName => _worldSceneName;
        public RuneShard[] AvailableShards => _availableShards;
        public RuneShard[] RequiredShards => _requiredShards;
        public NPCProfile[] Npcs => _npcs;
        public CaseObjective[] Objectives => _objectives;
        public CaseEnding[] Endings => _endings;
        public Sprite CoverArt => _coverArt;
        public string LockedTeaser => _lockedTeaser;
    }
}
