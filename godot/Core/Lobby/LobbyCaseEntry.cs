using G3MM4.Cases;

namespace G3MM4.Lobby
{
    /// <summary>
    /// One registry entry: a case plus an unlock override. A plain value;
    /// <c>default</c> (null case) means "not found", as in Unity.
    /// </summary>
    public readonly struct LobbyCaseEntry
    {
        public LobbyCaseEntry(ICaseData caseData, bool alwaysAvailable)
        {
            CaseData = caseData;
            AlwaysAvailable = alwaysAvailable;
        }

        public ICaseData CaseData { get; }
        /// <summary>If true, the case is selectable regardless of its prerequisites.</summary>
        public bool AlwaysAvailable { get; }
    }
}
