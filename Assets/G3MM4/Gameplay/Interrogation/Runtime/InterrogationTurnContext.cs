using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime
{
    /// <summary>
    /// Immutable snapshot of everything the prompt builder needs to assemble
    /// one interrogation turn. Constructed by the UI at send-time so the
    /// builder itself stays a pure function of its inputs.
    /// </summary>
    public readonly struct InterrogationTurnContext
    {
        public readonly NPCProfile Profile;
        public readonly string FallbackNpcName;
        public readonly string FallbackSystemPrompt;
        public readonly IReadOnlyList<string> ConversationHistory;
        public readonly CaseController CaseController;
        public readonly float CooperationLevel;
        public readonly bool InterrogationSucceeded;
        public readonly bool RevealCaseTruthAtMaxCooperation;
        public readonly string PlayerText;
        /// <summary>Lobby loadout carried into the case; null when the scene runs on its own.</summary>
        public readonly ShardLoadoutSnapshot Loadout;

        public InterrogationTurnContext(
            NPCProfile profile,
            string fallbackNpcName,
            string fallbackSystemPrompt,
            IReadOnlyList<string> conversationHistory,
            CaseController caseController,
            float cooperationLevel,
            bool interrogationSucceeded,
            bool revealCaseTruthAtMaxCooperation,
            string playerText)
            : this(profile, fallbackNpcName, fallbackSystemPrompt, conversationHistory, caseController,
                   cooperationLevel, interrogationSucceeded, revealCaseTruthAtMaxCooperation, playerText, null)
        {
        }

        public InterrogationTurnContext(
            NPCProfile profile,
            string fallbackNpcName,
            string fallbackSystemPrompt,
            IReadOnlyList<string> conversationHistory,
            CaseController caseController,
            float cooperationLevel,
            bool interrogationSucceeded,
            bool revealCaseTruthAtMaxCooperation,
            string playerText,
            ShardLoadoutSnapshot loadout)
        {
            Profile = profile;
            FallbackNpcName = fallbackNpcName;
            FallbackSystemPrompt = fallbackSystemPrompt;
            ConversationHistory = conversationHistory;
            CaseController = caseController;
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
