using System.Collections.Generic;

namespace G3MM4.Prompts
{
    /// <summary>
    /// A designer-editable prompt template. Placeholders wrapped in
    /// <c>{NAME}</c> are substituted by <see cref="PromptTemplateRenderer"/>.
    /// The metadata (purpose, DTO, difficulty, theme, grammar focus) is for
    /// humans and tooling; rendering ignores it.
    /// </summary>
    public interface IPromptAsset
    {
        string PromptId { get; }
        string Purpose { get; }
        string Template { get; }
        string DtoName { get; }
        string Difficulty { get; }
        string Theme { get; }
        string GrammarFocus { get; }
        IReadOnlyList<string> FewShots { get; }

        /// <summary>Few-shots plus template; see <see cref="PromptRawBuilder.Build"/>.</summary>
        string BuildRaw();
    }
}
