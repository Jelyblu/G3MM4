using UnityEngine;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Gameplay.Interrogation.Data
{
    public enum NPCDisposition
    {
        Friendly,
        Neutral,
        Suspicious,
        Hostile
    }

    public enum NPCRole
    {
        Detective,
        Suspect,
        Witness,
        Gatekeeper,
        Companion,
        Antagonist
    }

    /// <summary>
    /// Editable profile for NPC identity, interrogation behavior, and LLM prompt context.
    /// </summary>
    [CreateAssetMenu(fileName = "NPCProfile", menuName = "G3MM4/Data/NPC Profile")]
    public class NPCProfile : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _npcId;
        [SerializeField] private string _displayName;
        [SerializeField] private NPCRole _role;
        [SerializeField] private string _factionTag;
        [SerializeField] private Sprite _portrait;

        [Header("Interrogation")]
        [SerializeField] private NPCDisposition _disposition = NPCDisposition.Neutral;
        [Range(-1f, 1f)]
        [SerializeField] private float _baseTension;
        [Range(0f, 1f)]
        [SerializeField] private float _startingCooperation = 0.5f;
        [SerializeField] private string _grammarFocus;

        [Header("Prompting")]
        [Tooltip("Preferred: a versioned PromptAsset. If assigned, its BuildRaw() overrides the inline string below.")]
        [SerializeField] private PromptAsset _systemPromptAsset;

        [Tooltip("Legacy inline template. Kept for existing NPCs; new profiles should reference a PromptAsset instead.")]
        [TextArea(4, 12)]
        [SerializeField] private string _systemPrompt;

        [TextArea(2, 6)]
        [SerializeField] private string _shortBio;

        [Header("Rewards")]
        [SerializeField] private RuneShard[] _rewardShards;

        public string NpcId => _npcId;
        public string DisplayName => _displayName;
        public NPCRole Role => _role;
        public string FactionTag => _factionTag;
        public Sprite Portrait => _portrait;
        public NPCDisposition Disposition => _disposition;
        public float BaseTension => _baseTension;
        public float StartingCooperation => _startingCooperation;
        public string GrammarFocus => _grammarFocus;
        public PromptAsset SystemPromptAsset => _systemPromptAsset;

        /// <summary>
        /// Prompt to feed to the interrogation builder. Prefers the
        /// <see cref="SystemPromptAsset"/> when assigned so designers can
        /// edit the template as a versioned ScriptableObject; falls back
        /// to the legacy inline string for existing NPCs.
        /// </summary>
        public string SystemPrompt =>
            _systemPromptAsset != null && !string.IsNullOrWhiteSpace(_systemPromptAsset.Template)
                ? _systemPromptAsset.BuildRaw()
                : _systemPrompt;

        public string ShortBio => _shortBio;
        public RuneShard[] RewardShards => _rewardShards;
    }
}
