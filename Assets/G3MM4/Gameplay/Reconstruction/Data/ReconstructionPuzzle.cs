using G3MM4.Gameplay.Shards.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Reconstruction.Data
{
    /// <summary>
    /// One "Modo Simulación" puzzle (GDD §5.3): the player rebuilds an English
    /// sentence from scanned words so the crime hologram can replay it.
    /// Content is data — a new reconstruction is a new asset, never a code branch.
    /// </summary>
    [CreateAssetMenu(fileName = "ReconstructionPuzzle", menuName = "G3MM4/Data/Reconstruction Puzzle")]
    public class ReconstructionPuzzle : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _puzzleId;

        [Tooltip("Internal G3MM4 UI title (Spanish).")]
        [SerializeField] private string _title = "Reconstrucción de escena";

        [Tooltip("What G3MM4 tells the player to do (Spanish, internal UI).")]
        [TextArea(2, 4)]
        [SerializeField] private string _instruction = "Ordena las palabras para que la simulación reproduzca lo que pasó.";

        [Header("Language")]
        [Tooltip("The English sentence the hologram needs. Its words become the tiles.")]
        [SerializeField] private string _targetSentence;

        [Tooltip("Other word orders that are also correct English for this scene.")]
        [SerializeField] private string[] _acceptedVariants;

        [Tooltip("Planted 'virus' words that do not belong in the sentence.")]
        [SerializeField] private string[] _trapWords;

        [Tooltip("Keep the first word's capital letter on its tile (for names like 'Solace'). Otherwise it is lowercased so the tile does not give away the start.")]
        [SerializeField] private bool _keepFirstWordCase;

        [Tooltip("Grammar focus, e.g. past_simple, passive_voice. Used by docs and future difficulty scaling.")]
        [SerializeField] private string _grammarTag;

        [Header("Pressure")]
        [Tooltip("Seconds before the scene degrades. 0 = no timer.")]
        [Min(0f)]
        [SerializeField] private float _timeLimitSeconds = 60f;

        [Tooltip("Failed checks allowed before the simulation collapses. 0 = unlimited.")]
        [Min(0)]
        [SerializeField] private int _maxAttempts = 3;

        [Header("Narrative")]
        [Tooltip("What G3MM4 confirms when the hologram replays correctly (Spanish, internal UI).")]
        [TextArea(2, 4)]
        [SerializeField] private string _successText;

        [Tooltip("Shards whose words appear in this sentence. Informational for now; the loadout system will read it.")]
        [SerializeField] private RuneShard[] _relatedShards;

        public string PuzzleId => _puzzleId;
        public string Title => _title;
        public string Instruction => _instruction;
        public string TargetSentence => _targetSentence;
        public string[] AcceptedVariants => _acceptedVariants;
        public string[] TrapWords => _trapWords;
        public bool KeepFirstWordCase => _keepFirstWordCase;
        public string GrammarTag => _grammarTag;
        public float TimeLimitSeconds => _timeLimitSeconds;
        public int MaxAttempts => _maxAttempts;
        public string SuccessText => _successText;
        public RuneShard[] RelatedShards => _relatedShards;

        /// <summary>Target sentence first, then every non-empty variant.</summary>
        public string[] AcceptedSentences()
        {
            int extra = _acceptedVariants != null ? _acceptedVariants.Length : 0;
            var list = new System.Collections.Generic.List<string>(1 + extra);
            if (!string.IsNullOrWhiteSpace(_targetSentence))
                list.Add(_targetSentence);
            for (int i = 0; i < extra; i++)
            {
                if (!string.IsNullOrWhiteSpace(_acceptedVariants[i]))
                    list.Add(_acceptedVariants[i]);
            }
            return list.ToArray();
        }
    }
}
