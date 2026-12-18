using System;
using G3MM4.Game.Cases;
using G3MM4.Game.Inference;
using G3MM4.Game.Shared.UI;
using G3MM4.Game.Speech.Data;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>Inspector settings, scene references and the public events.</summary>
    public partial class InterrogationGameUI
    {
        [ExportGroup("NPC Settings")]
        /// <summary>Optional data asset. When assigned, it overrides the legacy name and prompt fields below.</summary>
        [Export] public NPCProfile NpcProfile { get; set; }
        [Export] public string NpcName { get; set; } = "Kaito";
        /// <summary>Optional case controller used to inject case facts and discovered clues into the prompt.</summary>
        [Export] public CaseController CaseController { get; set; }
        /// <summary>Allow the NPC to reveal the full case truth after cooperation reaches 100%.</summary>
        [Export] public bool RevealCaseTruthAtMaxCooperation { get; set; } = true;
        /// <summary>Allow this encounter to be closed after the NPC has answered at least once, even without max cooperation.</summary>
        [Export] public bool AllowExitAfterFirstResponse { get; set; }
        /// <summary>Clear the model's conversation/session state whenever a new interrogation encounter starts.</summary>
        [Export] public bool ResetModelSessionOnNewEncounter { get; set; } = true;
        [Export(PropertyHint.MultilineText)] public string SystemPrompt { get; set; } =
            "You are {NPC}, a hostile cyberpunk informant in a neon-lit bar. " +
            "You distrust corporate agents. The player is trying to extract " +
            "information about Server Zeta. Always respond in English, in character. " +
            "Score tension_level negatively when the player is rude OR when their " +
            "English grammar is clearly wrong; positively when they are respectful " +
            "and grammatically correct. " +
            "If the player's English has a clear grammar mistake, give a very short " +
            "correction in grammar_feedback (in English, one sentence). " +
            "If grammar is fine, leave grammar_feedback as an empty string.";
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("Speech")]
        /// <summary>G3MM4's voice: her own lines and her language module's notes. The NPC speaks with <see cref="NPCProfile.Voice"/>.</summary>
        [Export] public VoiceProfile PlayerVoice { get; set; }

        [ExportGroup("Help Tokens")]
        [Export] public Godot.Collections.Array<HelpToken> AvailableTokens { get; set; } = new();

        [ExportGroup("UI References")]
        [Export] public CanvasItem UiRoot { get; set; }
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label NpcNameLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Godot.Range CooperationBar { get; set; }
        [Export] public CanvasItem CooperationFill { get; set; }
        [Export] public Label CooperationLabel { get; set; }
        [Export] public ScrollContainer ChatScroll { get; set; }
        [Export] public Container ChatContent { get; set; }
        [Export] public Container TokensContainer { get; set; }
        [Export] public LineEdit InputField { get; set; }
        [Export] public BaseButton SendButton { get; set; }
        [Export] public BaseButton StopButton { get; set; }
        [Export] public Label StopButtonLabel { get; set; }
        /// <summary>Line inside the chat content shown while the NPC's answer is generated.</summary>
        [Export] public ThinkingIndicator ReplyWaiting { get; set; }

        [ExportGroup("Scenes")]
        [Export] public PackedScene ChatBubbleScene { get; set; }
        [Export] public PackedScene HelpTokenScene { get; set; }

        [ExportGroup("Cooperation Colors")]
        [Export] public Color CoopLowColor { get; set; } = new Color(1f, 0.15f, 0.25f, 1f);
        [Export] public Color CoopMidColor { get; set; } = new Color(1f, 0.7f, 0.2f, 1f);
        [Export] public Color CoopHighColor { get; set; } = new Color(0.1f, 0.9f, 0.5f, 1f);

        public event Action<NPCProfile> InterrogationSucceeded;
        public event Action<NPCProfile> InterrogationFailed;
        public event Action<NPCProfile, bool> InterrogationClosed;
        /// <summary>A new encounter began (chat cleared). Assist panels refresh their help here.</summary>
        public event Action EncounterStarted;
        /// <summary>A player turn ended, with or without an NPC answer.</summary>
        public event Action TurnFinished;
    }
}
