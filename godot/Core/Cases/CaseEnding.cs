namespace G3MM4.Cases
{
    /// <summary>One way a case can end. A plain value; the <c>CaseEndingData</c> resource stores one.</summary>
    public readonly struct CaseEnding
    {
        public CaseEnding(string endingId, string title, string summary)
        {
            EndingId = endingId;
            Title = title;
            Summary = summary;
        }

        public string EndingId { get; }
        public string Title { get; }
        public string Summary { get; }
    }
}
