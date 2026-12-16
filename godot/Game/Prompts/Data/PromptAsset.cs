using System.Collections.Generic;
using G3MM4.Prompts;
using Godot;

namespace G3MM4.Game.Prompts
{
    /// <summary>
    /// A designer-editable prompt template. Placeholders in the form
    /// <c>{NAME}</c> are substituted at runtime by <see cref="PromptTemplateRenderer"/>.
    /// </summary>
    [GlobalClass]
    public partial class PromptAsset : Resource, IPromptAsset
    {
        [ExportGroup("Identity")]
        /// <summary>Stable identifier, e.g. 'interrogation.default'.</summary>
        [Export] public string PromptId { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Purpose { get; set; } = "";

        [ExportGroup("Template")]
        [Export(PropertyHint.MultilineText)] public string Template { get; set; } = "";

        [ExportGroup("Metadata")]
        /// <summary>Expected structured-output DTO name. Empty for free text.</summary>
        [Export] public string DtoName { get; set; } = "";
        [Export] public string Difficulty { get; set; } = "";
        [Export] public string Theme { get; set; } = "";
        [Export] public string GrammarFocus { get; set; } = "";

        [ExportGroup("Few-shot examples (optional)")]
        [Export] public string[] FewShots { get; set; } = System.Array.Empty<string>();

        IReadOnlyList<string> IPromptAsset.FewShots => FewShots;

        public string BuildRaw() => PromptRawBuilder.Build(Template, FewShots);
    }
}
