namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Filters the LLM's <c>grammar_feedback</c> field so we only surface
    /// actual English corrections to the player. Small models sometimes
    /// return meta-commentary about the NPC's own tone or character voice —
    /// those are discarded here.
    /// </summary>
    public static class InterrogationGrammarFilter
    {
        /// <summary>
        /// Returns the feedback to display, or empty when the raw feedback
        /// is meta-commentary rather than a language correction.
        /// </summary>
        public static string ForDisplay(string rawFeedback, bool eidolonActive)
        {
            if (string.IsNullOrWhiteSpace(rawFeedback)) return "";

            string feedback = rawFeedback.Trim();
            if (IsMetaCommentary(feedback)) return "";
            if (eidolonActive && !LooksLikeCorrection(feedback)) return "";
            return feedback;
        }

        private static bool IsMetaCommentary(string feedback)
        {
            if (string.IsNullOrWhiteSpace(feedback)) return false;
            string value = feedback.ToLowerInvariant();
            return EidolonNarrativeDirectives.ContainsAny(value,
                "the response successfully", "response successfully",
                "the response conveys",     "the response conveyed",
                "response conveys",         "response balances",
                "aligning with",            "aligns with",
                "adhering to",              "character profile",
                "character's",              "npc's",
                "roleplay",                 "in-character",
                "emotional vulnerability",  "emotional nuance",
                "vulnerability with guardedness",
                "tone is",                  "fitting the",
                "established emotional",    "required by the character",
                "required tone",            "grammar is simple",
                "successfully introduces",  "maintaining immediate cooperation");
        }

        private static bool LooksLikeCorrection(string feedback)
        {
            if (string.IsNullOrWhiteSpace(feedback)) return false;
            string value = feedback.Trim().ToLowerInvariant();
            return value.StartsWith("try:") || value.StartsWith("use:")
                || value.StartsWith("say:") || value.StartsWith("correction:")
                || value.StartsWith("better:")
                || EidolonNarrativeDirectives.ContainsAny(value,
                    "you wrote", "should be", "instead of", "spelling",
                    "grammar", "capitalize", "tense", "word order",
                    "article", "preposition", "question should", "phrase should");
        }
    }
}
