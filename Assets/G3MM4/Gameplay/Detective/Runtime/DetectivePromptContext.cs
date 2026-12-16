using System.Collections.Generic;
using G3MM4.Gameplay.Detective.Data;

namespace G3MM4.Gameplay.Detective.Runtime
{
    /// <summary>An English world word and its Spanish meaning, as G3MM4 knows it.</summary>
    public readonly struct DetectiveWord
    {
        public DetectiveWord(string word, string meaning)
        {
            Word = word ?? string.Empty;
            Meaning = meaning ?? string.Empty;
        }

        public string Word { get; }
        public string Meaning { get; }
    }

    /// <summary>
    /// Everything the communicator prompt needs, in plain types so the
    /// prompt can be built and tested without a scene.
    /// </summary>
    public sealed class DetectivePromptContext
    {
        public DetectivePromptContext(
            string persona,
            string caseTitle,
            string briefing,
            string objectiveTitle,
            string objectiveDescription,
            IReadOnlyList<DetectiveWord> knownWords,
            DetectiveQuestionKind kind,
            string question,
            int hintsLeft)
        {
            Persona = persona ?? string.Empty;
            CaseTitle = caseTitle ?? string.Empty;
            Briefing = briefing ?? string.Empty;
            ObjectiveTitle = objectiveTitle ?? string.Empty;
            ObjectiveDescription = objectiveDescription ?? string.Empty;
            KnownWords = knownWords ?? new DetectiveWord[0];
            Kind = kind;
            Question = question ?? string.Empty;
            HintsLeft = hintsLeft;
        }

        public string Persona { get; }
        public string CaseTitle { get; }
        public string Briefing { get; }
        public string ObjectiveTitle { get; }
        public string ObjectiveDescription { get; }
        public IReadOnlyList<DetectiveWord> KnownWords { get; }
        public DetectiveQuestionKind Kind { get; }
        public string Question { get; }
        public int HintsLeft { get; }
    }
}
