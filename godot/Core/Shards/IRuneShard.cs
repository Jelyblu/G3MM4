namespace G3MM4.Shards
{
    /// <summary>
    /// Editable vocabulary unit used by cases, interrogations and the loadout.
    /// Implemented by the <c>RuneShard</c> resource.
    /// </summary>
    public interface IRuneShard
    {
        string RuneId { get; }
        string DisplayName { get; }
        /// <summary>English word or phrase used by the world.</summary>
        string AncestralWord { get; }
        /// <summary>Spanish meaning shown in G3MM4's internal UI.</summary>
        string BajoDialecto { get; }
        RuneShardCategory Category { get; }
        RuneShardRarity Rarity { get; }
        RuneShardState InitialState { get; }
        string GrammarTag { get; }
        string TopicTag { get; }
        string FactionTag { get; }
        int PowerLevel { get; }
        string Description { get; }
    }
}
