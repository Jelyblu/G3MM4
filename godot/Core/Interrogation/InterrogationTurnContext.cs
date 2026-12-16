using System;
using System.Collections.Generic;
using G3MM4.Cases;
using G3MM4.Shards;

namespace G3MM4.Interrogation
{
    /// <summary>
    /// Immutable snapshot of everything the prompt builder needs to assemble
    /// one interrogation turn. Constructed by the UI at send-time so the
    /// builder itself stays a pure function of its inputs.
    /// Unity carried the CaseController; the builder only read its case data
    /// (<c>CaseData ?? State.Case</c>), <c>State</c> and <c>Inventory</c>, so
    /// those three are carried instead and Core stays free of Godot nodes.
    /// </summary>
    public readonly struct InterrogationTurnContext
    {
        public readonly INpcProfile Profile;
        public readonly string FallbackNpcName;
        public readonly string FallbackSystemPrompt;
        public readonly IReadOnlyList<string> ConversationHistory;
        /// <summary>The running case, already resolved as Unity's <c>CaseData ?? State.Case</c>; null without a case.</summary>
        public readonly ICaseData CaseData;
        public readonly CaseRuntimeState CaseState;
        public readonly RuneShardInventory Inventory;
        public readonly float CooperationLevel;
        public readonly bool InterrogationSucceeded;
        public readonly bool RevealCaseTruthAtMaxCooperation;
        public readonly string PlayerText;
        /// <summary>Lobby loadout carried into the case; null when the scene runs on its own.</summary>
        public readonly ShardLoadoutSnapshot Loadout;

        public InterrogationTurnContext(
            INpcProfile profile,
            string fallbackNpcName,
            string fallbackSystemPrompt,
            IReadOnlyList<string> conversationHistory,
            ICaseData caseData,
            CaseRuntimeState caseState,
            RuneShardInventory inventory,
            float cooperationLevel,
            bool interrogationSucceeded,
            bool revealCaseTruthAtMaxCooperation,
            string playerText,
            ShardLoadoutSnapshot loadout = null)
        {
            Profile = profile;
            FallbackNpcName = fallbackNpcName;
            FallbackSystemPrompt = fallbackSystemPrompt;
            ConversationHistory = conversationHistory;
            CaseData = caseData;
            CaseState = caseState;
            Inventory = inventory;
            CooperationLevel = cooperationLevel;
            InterrogationSucceeded = interrogationSucceeded;
            RevealCaseTruthAtMaxCooperation = revealCaseTruthAtMaxCooperation;
            PlayerText = playerText;
            Loadout = loadout;
        }

        public string ActiveNpcName =>
            Profile != null && !string.IsNullOrWhiteSpace(Profile.DisplayName)
                ? Profile.DisplayName : FallbackNpcName;

        public string ActiveSystemPrompt =>
            Profile != null && !string.IsNullOrWhiteSpace(Profile.SystemPrompt)
                ? Profile.SystemPrompt : FallbackSystemPrompt;

        public string ActiveGrammarFocus =>
            Profile != null ? Profile.GrammarFocus : "";

        public bool IsEidolonActive =>
            Profile != null &&
            (Profile.Role == NPCRole.Companion ||
             string.Equals(Profile.NpcId, "eidolon_404", StringComparison.OrdinalIgnoreCase));
    }
}
