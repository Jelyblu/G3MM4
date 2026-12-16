using System.Collections.Generic;
using System.Text;

namespace G3MM4.Prompts
{
    public static class PromptRawBuilder
    {
        /// <summary>
        /// Combines the few-shot blocks (trimmed, blank ones skipped, each
        /// followed by an empty line) with the template, ready for
        /// <see cref="PromptTemplateRenderer"/>. Lines end in '\n' on every
        /// platform, matching what Unity produced on Linux and Android.
        /// </summary>
        public static string Build(string template, IReadOnlyList<string> fewShots)
        {
            if (fewShots == null || fewShots.Count == 0)
                return template ?? "";

            var sb = new StringBuilder();
            foreach (var shot in fewShots)
            {
                if (string.IsNullOrWhiteSpace(shot)) continue;
                sb.Append(shot.Trim()).Append('\n');
                sb.Append('\n');
            }
            sb.Append(template ?? "");
            return sb.ToString();
        }
    }
}
