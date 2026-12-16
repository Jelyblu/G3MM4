using G3MM4.Prompts;

namespace G3MM4.Interrogation
{
    public static class NpcSystemPrompt
    {
        /// <summary>
        /// Prefers the prompt asset when it has a non-blank template, so
        /// designers edit prompts as versioned resources; otherwise falls
        /// back to the legacy inline string for older NPCs.
        /// </summary>
        public static string Resolve(IPromptAsset asset, string legacyInline) =>
            asset != null && !string.IsNullOrWhiteSpace(asset.Template)
                ? asset.BuildRaw()
                : legacyInline;
    }
}
