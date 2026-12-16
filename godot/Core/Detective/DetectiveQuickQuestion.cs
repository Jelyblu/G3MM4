namespace G3MM4.Detective
{
    /// <summary>
    /// One preset button of the communicator. Label and question are Spanish
    /// because the communicator is G3MM4's internal UI (GDD §3). A plain
    /// value; the <c>DetectiveQuickQuestionData</c> resource stores one.
    /// </summary>
    public readonly struct DetectiveQuickQuestion
    {
        public DetectiveQuickQuestion(string label, string question, DetectiveQuestionKind kind)
        {
            Label = label;
            Question = question;
            Kind = kind;
        }

        public string Label { get; }
        public string Question { get; }
        public DetectiveQuestionKind Kind { get; }
    }
}
