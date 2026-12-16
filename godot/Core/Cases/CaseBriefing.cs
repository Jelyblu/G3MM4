namespace G3MM4.Cases
{
    public static class CaseBriefing
    {
        /// <summary>Spanish briefing when it is not blank, otherwise the English one (never null).</summary>
        public static string ForCommunicator(string briefing, string briefingSpanish) =>
            !string.IsNullOrWhiteSpace(briefingSpanish) ? briefingSpanish : (briefing ?? string.Empty);
    }
}
