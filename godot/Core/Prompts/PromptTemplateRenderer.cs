using System.Collections.Generic;
using System.Text;

namespace G3MM4.Prompts
{
    /// <summary>
    /// Substitutes <c>{PLACEHOLDER}</c> tokens in a prompt template.
    /// Missing placeholders are left in place so the model sees them
    /// literally, which makes a broken substitution easy to spot in a bug
    /// report. Substitutions with no matching token are ignored.
    /// </summary>
    public static class PromptTemplateRenderer
    {
        public static string Render(string template, IReadOnlyDictionary<string, string> substitutions)
        {
            if (string.IsNullOrEmpty(template) || substitutions == null || substitutions.Count == 0)
                return template ?? "";

            var sb = new StringBuilder(template.Length + 128);
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c == '{')
                {
                    int close = template.IndexOf('}', i + 1);
                    if (close > i + 1)
                    {
                        string key = template.Substring(i + 1, close - i - 1);
                        if (substitutions.TryGetValue(key, out string value))
                        {
                            sb.Append(value);
                            i = close + 1;
                            continue;
                        }
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }
    }
}
