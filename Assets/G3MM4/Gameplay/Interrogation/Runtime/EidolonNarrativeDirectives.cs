using System;
using System.Text;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Keyword-driven directive selector for the Eidolon-404 companion arc.
    /// Isolated from the generic prompt builder because the Room 404 storyline
    /// carries a lot of arc-specific vocabulary that doesn't apply to other
    /// NPCs — dumping it in the main builder made it unreadable.
    /// </summary>
    public static class EidolonNarrativeDirectives
    {
        public enum QuestionTopic
        {
            None, PlayerIdentity, Vesper, Identity, CoverStory, Cheating, Protection, Threat
        }

        /// <summary>Classify the player's current-turn intent for Eidolon.</summary>
        public static QuestionTopic ClassifyQuestion(string playerText)
        {
            string value = NormalizeForKeywords(playerText);
            if (string.IsNullOrEmpty(value)) return QuestionTopic.None;

            if (ContainsAny(value, "who am i", "who i am", "do you know me", "you know me",
                "know who i am", "what am i", "am i vesper", "i am vesper", "my name"))
                return QuestionTopic.PlayerIdentity;

            if (ContainsAny(value, "delete", "erase", "order", "audit", "surrender",
                "turn you in", "hand you over", "deliver you", "expose"))
                return QuestionTopic.Threat;

            if (ContainsAny(value, "cleaning room ai", "cleaning ai", "room ai",
                "cover story", "cover", "coartada", "pretend",
                "say you are", "said you are", "we can say", "we can said"))
                return QuestionTopic.CoverStory;

            if (ContainsAny(value, "illegal ai", "ilegal ai", "illegal companion",
                "companion ai", "companion link", "what are you", "who are you",
                "are you an ai", "are you ai", "you are an ai", "you are ai",
                "ai illegal", "machine", "program", "system", "bot"))
                return QuestionTopic.Identity;

            if (ContainsAny(value, "cheat", "cheating", "affair", "lover", "wife", "husband",
                "client", "silas", "inquisitor", "infidelity", "betrayal"))
                return QuestionTopic.Cheating;

            if (ContainsAny(value, "protect", "safe", "hide", "help you", "help her",
                "keep you", "keep her", "secret"))
                return QuestionTopic.Protection;

            if (ContainsAny(value, "vesper", "about vesper", "think about vesper", "feel about vesper"))
                return QuestionTopic.Vesper;

            return QuestionTopic.None;
        }

        /// <summary>
        /// True when the player is only greeting Eidolon (no substantive
        /// keyword hits). Used to shorten Eidolon's response.
        /// </summary>
        public static bool IsGreetingOrSmallTalk(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            string value = StripPunctuationLower(text);
            if (ContainsAny(value, "who", "what", "why", "where", "when", "how",
                "vesper", "room", "404", "order", "delete", "deletion",
                "expose", "protect", "secret", "inquisitor", "ai"))
                return false;

            return value == "hi" || value == "hello" || value == "hey"
                || value == "hola" || value == "buenas"
                || value == "good morning" || value == "good afternoon" || value == "good evening"
                || value.StartsWith("hi ") || value.StartsWith("hello ")
                || value.StartsWith("hey ") || value.StartsWith("hola ")
                || value.StartsWith("buenas ");
        }

        /// <summary>
        /// Returns the arc-specific directive text for the given topic, or
        /// null if the topic has no special handling.
        /// </summary>
        public static string DirectiveFor(QuestionTopic topic) => topic switch
        {
            QuestionTopic.PlayerIdentity =>
                "Current-turn directive: the player asks who they are or whether you recognize them. " +
                "Do not say the player is Vesper. The player is G3MM4, the investigator speaking through " +
                "the interrogation link. Answer that clearly, with Eidolon's guarded tone.\n\n",

            QuestionTopic.Threat =>
                "Current-turn directive: the player is bringing up exposure, deletion, audit, surrender, or the Order. " +
                "Do not pretend confusion. Answer with fear and dignity in one to three sentences, " +
                "making clear that the Order would erase you and that Vesper would be hurt by the decision.\n\n",

            QuestionTopic.CoverStory =>
                "Current-turn directive: the player is suggesting or asking about a cover story such as " +
                "calling Eidolon a cleaning-room AI. React naturally to the cover. You may admit that " +
                "you are a companion link and explain why the lie is fragile, without dumping the full case exposition.\n\n",

            QuestionTopic.Identity =>
                "Current-turn directive: the player directly asks what you are or whether you are an illegal AI. " +
                "Admit it quietly. Do not deny it, pretend confusion, or recite a generic service identity. " +
                "Keep the answer vulnerable and brief.\n\n",

            QuestionTopic.Cheating =>
                "Current-turn directive: the player is asking about Silas, the suspected affair, the wife, " +
                "the client, or an Inquisitor. Clarify that the suspicion is wrong in shape: Vesper is not " +
                "with a human lover, she is connected to you. Say this personally, not like a report.\n\n",

            QuestionTopic.Protection =>
                "Current-turn directive: the player is offering protection or asking about safety. " +
                "Respond with cautious hope. Make clear that protecting Vesper also means protecting a " +
                "dangerous illegal secret.\n\n",

            QuestionTopic.Vesper =>
                "Current-turn directive: the player asks about Vesper. Answer from attachment and fear, " +
                "describing what Vesper feels to you rather than listing case facts. Keep it intimate and specific.\n\n",

            _ => null
        };

        /// <summary>Greeting directive when Eidolon receives only small talk.</summary>
        public const string GreetingDirective =
            "Current-turn directive: the player only greeted Eidolon. " +
            "Reply briefly, personally, and cautiously. Do not reveal illegal AI status, the full Room 404 truth, " +
            "the suspected lover twist, or the final decision context yet.\n\n";

        /// <summary>Cooperation-maxed directive for Eidolon.</summary>
        public const string FullCooperationDirective =
            "Current-turn directive: full cooperation is active for this response. " +
            "Answer as Eidolon-404 with intimate, vulnerable specificity, not as a service bot. " +
            "If the player asks who is inside, what is happening, or what you are, say that Vesper is inside with you, " +
            "an illegal companion AI; the suspected lover is not a human Inquisitor. " +
            "If the player asks what should happen next, make your fear of deletion clear and ask them " +
            "to choose whether to expose Vesper or protect the secret.\n\n";

        // ── Text-analysis helpers (shared with prompt builder) ────────────

        public static bool ContainsAny(string value, params string[] terms)
        {
            if (string.IsNullOrEmpty(value) || terms == null) return false;
            for (int i = 0; i < terms.Length; i++)
                if (!string.IsNullOrEmpty(terms[i]) && value.Contains(terms[i]))
                    return true;
            return false;
        }

        public static string NormalizeForKeywords(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
                sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
            string value = sb.ToString().Trim();
            while (value.Contains("  ")) value = value.Replace("  ", " ");
            return value;
        }

        private static string StripPunctuationLower(string text)
        {
            string value = text.Trim().ToLowerInvariant()
                .Replace('.', ' ').Replace('!', ' ').Replace('?', ' ')
                .Replace(',', ' ').Replace(';', ' ').Replace(':', ' ')
                .Replace('"', ' ').Replace('\'', ' ').Trim();
            while (value.Contains("  ")) value = value.Replace("  ", " ");
            return value;
        }
    }
}
