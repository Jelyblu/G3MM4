using System.Text;
using UnityEngine;

namespace G3MM4.Gameplay.Prompts.Data
{
    /// <summary>
    /// A designer-editable prompt template stored as a
    /// <see cref="ScriptableObject"/>. Placeholders wrapped in <c>{NAME}</c>
    /// are substituted at runtime by <see cref="PromptTemplateRenderer"/>.
    ///
    /// Editable metadata (purpose, expected DTO, difficulty, theme,
    /// grammar focus) is stored for humans and for future tooling — it
    /// isn't consumed by the render itself, but it lets a designer or
    /// agent understand the prompt without reading calling code.
    /// </summary>
    [CreateAssetMenu(fileName = "Prompt", menuName = "G3MM4/Data/Prompt Asset", order = 100)]
    public class PromptAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable identifier for lookup, e.g. 'interrogation.default' or 'translation.free_gen'.")]
        [SerializeField] private string _promptId;

        [Tooltip("Short description of when this prompt is used.")]
        [TextArea(2, 4)]
        [SerializeField] private string _purpose;

        [Header("Template")]
        [Tooltip("Prompt body. Placeholders in the form {NAME} are substituted at render time.")]
        [TextArea(6, 40)]
        [SerializeField] private string _template;

        [Header("Metadata")]
        [Tooltip("Expected structured-output DTO name (e.g. InterrogationResponse). Empty for free-text.")]
        [SerializeField] private string _dtoName;

        [Tooltip("Optional difficulty hint. Not used by runtime — for designer reference.")]
        [SerializeField] private string _difficulty;

        [Tooltip("Optional theme/topic. Not used by runtime — for designer reference.")]
        [SerializeField] private string _theme;

        [Tooltip("Optional grammar focus point (past simple, conditional, etc.). Not used by runtime.")]
        [SerializeField] private string _grammarFocus;

        [Header("Few-shot examples (optional)")]
        [Tooltip("Concrete input/output pairs prepended to the template. One block per element.")]
        [TextArea(3, 10)]
        [SerializeField] private string[] _fewShots;

        public string PromptId     => _promptId;
        public string Purpose      => _purpose;
        public string Template     => _template;
        public string DtoName      => _dtoName;
        public string Difficulty   => _difficulty;
        public string Theme        => _theme;
        public string GrammarFocus => _grammarFocus;
        public string[] FewShots   => _fewShots;

        /// <summary>
        /// Combine <see cref="FewShots"/> (if any) with the template into
        /// one string that <see cref="PromptTemplateRenderer"/> can then
        /// substitute placeholders into.
        /// </summary>
        public string BuildRaw()
        {
            if (_fewShots == null || _fewShots.Length == 0)
                return _template ?? "";

            var sb = new StringBuilder();
            foreach (var shot in _fewShots)
            {
                if (string.IsNullOrWhiteSpace(shot)) continue;
                sb.AppendLine(shot.Trim());
                sb.AppendLine();
            }
            sb.Append(_template ?? "");
            return sb.ToString();
        }
    }
}
