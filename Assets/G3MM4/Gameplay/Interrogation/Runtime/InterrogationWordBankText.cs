namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Text editing for the Medium-mode word bank: appending a tapped word
    /// and removing the last one. Pure so it can be tested.
    /// </summary>
    public static class InterrogationWordBankText
    {
        /// <summary>Punctuation sticks to the previous word ("case?"); words get a space.</summary>
        public static string Append(string current, string word)
        {
            current ??= "";
            if (string.IsNullOrEmpty(word)) return current;
            bool glue = word == "?" || word == "." || word == "," || word == "!" || current.Length == 0;
            return glue ? current + word : current + " " + word;
        }

        public static string RemoveLast(string current)
        {
            if (string.IsNullOrEmpty(current)) return "";
            string t = current.TrimEnd();
            int cut = t.LastIndexOf(' ');
            return cut < 0 ? "" : t.Substring(0, cut);
        }
    }
}
