using System.Collections.Generic;
using System.Text;
using G3MM4.Gameplay.Prompts.Data;

namespace G3MM4.Gameplay.Prompts.Runtime
{
    /// <summary>
    /// Substitutes <c>{PLACEHOLDER}</c> tokens in a prompt template with
    /// runtime values. Missing placeholders are left in place so the model
    /// sees them literally — useful when debugging a broken substitution.
    /// Extra substitutions that don't match anything in the template are
    /// silently ignored.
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

        /// <summary>
        /// Convenience wrapper: build the raw text (few-shots + template)
        /// from the asset and render it against <paramref name="substitutions"/>.
        /// </summary>
        public static string Render(PromptAsset asset, IReadOnlyDictionary<string, string> substitutions)
        {
            if (asset == null) return "";
            return Render(asset.BuildRaw(), substitutions);
        }
    }
}
