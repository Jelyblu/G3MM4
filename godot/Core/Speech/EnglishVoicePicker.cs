using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// Picks the voice for the game's English world text: the preferred locale first (en-US or
    /// en-GB), then the other of the two, then any English voice. No English voice means no voice:
    /// a Spanish voice reading English would teach the wrong sounds.
    /// </summary>
    public static class EnglishVoicePicker
    {
        public const string DefaultLocale = "en-US";

        /// <summary>The id of the best voice, or null when none is English.</summary>
        public static string Pick(IEnumerable<SpeechVoice> voices, string preferredLocale = DefaultLocale)
        {
            if (voices == null) return null;
            string preferred = Normalize(string.IsNullOrWhiteSpace(preferredLocale) ? DefaultLocale : preferredLocale);
            string other = preferred == "en-gb" ? "en-us" : "en-gb";

            string best = null;
            int bestRank = int.MaxValue;
            foreach (var voice in voices)
            {
                if (string.IsNullOrEmpty(voice.Id)) continue;
                // A network voice needs a connection and may not answer offline; ties break by id so the pick never depends on list order.
                int rank = Rank(Normalize(voice.Language), preferred, other);
                if (rank == int.MaxValue) continue;
                rank = rank * 2 + (IsNetworkVoice(voice.Id) ? 1 : 0);
                if (rank < bestRank || (rank == bestRank && string.CompareOrdinal(voice.Id, best) < 0))
                {
                    best = voice.Id;
                    bestRank = rank;
                }
            }
            return best;
        }

        /// <summary>"en_US", "EN-us" and "en-US" are the same locale.</summary>
        public static string Normalize(string language) =>
            (language ?? "").Trim().Replace('_', '-').ToLowerInvariant();

        public static bool IsEnglish(string language)
        {
            string l = Normalize(language);
            return l == "en" || l.StartsWith("en-", StringComparison.Ordinal);
        }

        /// <summary>Android names its online voices "…-network" (e.g. "en-us-x-sfg-network").</summary>
        public static bool IsNetworkVoice(string id) =>
            (id ?? "").IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0;

        private static int Rank(string language, string preferred, string other)
        {
            if (!IsEnglish(language)) return int.MaxValue;
            if (language == preferred) return 0;
            if (language.StartsWith(preferred + "-", StringComparison.Ordinal)) return 1;
            if (language == other) return 2;
            return 3;
        }
    }
}
