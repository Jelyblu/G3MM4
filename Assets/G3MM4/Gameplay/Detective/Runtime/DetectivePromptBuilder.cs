using System.Text;
using G3MM4.Gameplay.Detective.Data;

namespace G3MM4.Gameplay.Detective.Runtime
{
    /// <summary>
    /// Builds the prompts Marius answers through the communicator. The
    /// prompt is written in English (the model follows it better) but asks
    /// for an answer in neutral Spanish, because the communicator is
    /// G3MM4's internal UI. World words stay in English so the player keeps
    /// seeing the vocabulary they are learning.
    /// </summary>
    public static class DetectivePromptBuilder
    {
        public const int MaxSentences = 3;

        public static string BuildQuestion(DetectivePromptContext ctx)
        {
            if (ctx == null) return string.Empty;
            var sb = new StringBuilder();
            sb.Append("[DetectiveHint]\n");
            AppendPersona(sb, ctx);
            AppendCase(sb, ctx);
            AppendKnownWords(sb, ctx);
            sb.Append("\nTask: ").Append(TaskFor(ctx.Kind)).Append('\n');
            AppendAnswerRules(sb);
            sb.Append("Questions G3MM4 can still ask after this one: ").Append(ctx.HintsLeft).Append('\n');
            sb.Append("\nG3MM4 asks: ").Append(ctx.Question.Trim()).Append('\n');
            return sb.ToString();
        }

        public static string BuildBriefing(DetectivePromptContext ctx)
        {
            if (ctx == null) return string.Empty;
            var sb = new StringBuilder();
            sb.Append("[MissionBriefing]\n");
            AppendPersona(sb, ctx);
            AppendCase(sb, ctx);
            sb.Append("\nTask: brief G3MM4 on this case before it starts. Say what happened, ")
              .Append("where G3MM4 is going and what it should look for first. Do not reveal who is guilty.\n");
            AppendAnswerRules(sb);
            return sb.ToString();
        }

        public static string TaskFor(DetectiveQuestionKind kind)
        {
            switch (kind)
            {
                case DetectiveQuestionKind.NextStep:
                    return "G3MM4 is stuck. Give one nudge toward the current objective. " +
                           "Point to what to look at or who to talk to, never the full solution.";
                case DetectiveQuestionKind.Vocabulary:
                    return "Explain the meaning of the English word or phrase G3MM4 asks about, " +
                           "with one short English example sentence from the case world.";
                case DetectiveQuestionKind.Grammar:
                    return "Explain the English grammar point G3MM4 asks about in simple terms, " +
                           "with one short English example sentence G3MM4 could use in an interrogation.";
                default:
                    return "Answer G3MM4's question as its mentor. If the question would give away the " +
                           "solution, give a hint instead.";
            }
        }

        private static void AppendPersona(StringBuilder sb, DetectivePromptContext ctx)
        {
            sb.Append(ctx.Persona.Trim()).Append('\n');
            sb.Append("Stay in character and do not mention that you are a model.\n");
        }

        private static void AppendCase(StringBuilder sb, DetectivePromptContext ctx)
        {
            if (ctx.CaseTitle.Length > 0) sb.Append("\nCase: ").Append(ctx.CaseTitle).Append('\n');
            if (ctx.Briefing.Length > 0) sb.Append("Case briefing: ").Append(ctx.Briefing.Trim()).Append('\n');
            if (ctx.ObjectiveTitle.Length > 0)
            {
                sb.Append("Current objective: ").Append(ctx.ObjectiveTitle);
                if (ctx.ObjectiveDescription.Length > 0) sb.Append(" - ").Append(ctx.ObjectiveDescription.Trim());
                sb.Append('\n');
            }
        }

        private static void AppendKnownWords(StringBuilder sb, DetectivePromptContext ctx)
        {
            if (ctx.KnownWords.Count == 0)
            {
                sb.Append("Words G3MM4 has decoded so far: none yet.\n");
                return;
            }

            sb.Append("Words G3MM4 has decoded so far (English = Spanish):\n");
            foreach (var word in ctx.KnownWords)
            {
                if (word.Word.Length == 0) continue;
                sb.Append("- ").Append(word.Word);
                if (word.Meaning.Length > 0) sb.Append(" = ").Append(word.Meaning);
                sb.Append('\n');
            }
        }

        private static void AppendAnswerRules(StringBuilder sb)
        {
            sb.Append("Answer rules: reply in neutral Spanish with no regional slang. ")
              .Append("Keep English words from the case world in English, in quotes. ")
              .Append("Maximum ").Append(MaxSentences).Append(" sentences. No lists, no markdown.\n");
        }
    }
}
