using UnityEngine;

namespace G3MM4.Gameplay.Shards.Data
{
    public enum RuneShardCategory
    {
        Verb,
        Noun,
        Adjective,
        Adverb,
        Phrase,
        Quantity,
        Protocol
    }

    public enum RuneShardRarity
    {
        Common,
        Rare,
        Epic
    }

    public enum RuneShardState
    {
        Locked,
        Discovered,
        Unlocked,
        Equipped
    }

    /// <summary>
    /// Editable vocabulary unit used by cases, interrogations, and future loadout systems.
    /// </summary>
    [CreateAssetMenu(fileName = "RuneShard", menuName = "G3MM4/Data/Rune Shard")]
    public class RuneShard : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _runeId;
        [SerializeField] private string _displayName;

        [Header("Language")]
        [Tooltip("English word or phrase used by the world.")]
        [SerializeField] private string _ancestralWord;

        [Tooltip("Spanish meaning shown in G3MM4's internal UI.")]
        [SerializeField] private string _bajoDialecto;

        [Header("Classification")]
        [SerializeField] private RuneShardCategory _category;
        [SerializeField] private RuneShardRarity _rarity = RuneShardRarity.Common;
        [SerializeField] private RuneShardState _initialState = RuneShardState.Locked;
        [SerializeField] private string _grammarTag;
        [SerializeField] private string _topicTag;
        [SerializeField] private string _factionTag;
        [Min(1)]
        [SerializeField] private int _powerLevel = 1;

        [Header("Presentation")]
        [TextArea(2, 5)]
        [SerializeField] private string _description;

        public string RuneId => _runeId;
        public string DisplayName => _displayName;
        public string AncestralWord => _ancestralWord;
        public string BajoDialecto => _bajoDialecto;
        public RuneShardCategory Category => _category;
        public RuneShardRarity Rarity => _rarity;
        public RuneShardState InitialState => _initialState;
        public string GrammarTag => _grammarTag;
        public string TopicTag => _topicTag;
        public string FactionTag => _factionTag;
        public int PowerLevel => _powerLevel;
        public string Description => _description;
    }
}
