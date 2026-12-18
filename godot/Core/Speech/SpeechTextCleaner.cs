using System.Text.RegularExpressions;

namespace G3MM4.Speech
{
    /// <summary>
    /// Turns a label's text into what the voice should read: no BBCode or markdown emphasis
    /// (a voice reads "[b]" and "*" aloud), one space between words, and at most
    /// <c>maxCharacters</c>, cut at a sentence end when there is one, else at a word.
    /// </summary>
    public static class SpeechTextCleaner
    {
        public const int DefaultMaxCharacters = 600;

        // Lowercase tags only: world text like "[REDACTED]" is meant to be read.
        private static readonly Regex BbCode = new(@"\[/?[a-z_]+(=[^\]]*)?( [^\]]*)?\]", RegexOptions.Compiled);
        private static readonly Regex Emphasis = new(@"[*_~`]+", RegexOptions.Compiled);
        private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

        public static string Clean(string text, int maxCharacters = DefaultMaxCharacters)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string clean = BbCode.Replace(text, "");
            clean = Emphasis.Replace(clean, "");
            clean = Spaces.Replace(clean, " ").Trim();
            return Cap(clean, maxCharacters);
        }

        private static string Cap(string text, int max)
        {
            if (max <= 0 || text.Length <= max) return text;
            string head = text.Substring(0, max);
            int sentence = head.LastIndexOfAny(new[] { '.', '!', '?' });
            if (sentence >= max / 2) return head.Substring(0, sentence + 1);
            int word = head.LastIndexOf(' ');
            return (word > 0 ? head.Substring(0, word) : head).TrimEnd();
        }
    }
}
