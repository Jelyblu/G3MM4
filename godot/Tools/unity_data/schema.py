"""Field maps from the Unity data classes to the Godot resources.

Each class lists (unity_field, godot_property, kind, default). Kinds:
  str int float bool enum  scalar values
  ref                      one asset reference (None when empty)
  refs:<Class>             typed array of asset references
  strs                     PackedStringArray
  sprite                   Sprite reference -> Texture2D or AtlasTexture
  subs:<Class>             typed array of nested struct values (sub-resources)
Defaults are the Unity field initializers, used when an asset predates a field
and for the fields a seeder leaves untouched.
"""

PERSONA = ("You are Marius, G3MM4's detective mentor. G3MM4 is a robot detective learning English. "
           "You talk to G3MM4 only through a secure communicator, with a calm cyberpunk noir voice.")

# Godot script path of every resource class (res:// relative to godot/).
SCRIPTS = {
    "CaseData": "Game/Cases/Data/CaseData.cs",
    "CaseObjectiveData": "Game/Cases/Data/CaseObjectiveData.cs",
    "CaseEndingData": "Game/Cases/Data/CaseEndingData.cs",
    "DetectiveCommunicatorConfig": "Game/Detective/Data/DetectiveCommunicatorConfig.cs",
    "DetectiveQuickQuestionData": "Game/Detective/Data/DetectiveQuickQuestionData.cs",
    "HelpToken": "Game/Interrogation/Data/HelpToken.cs",
    "NPCProfile": "Game/Interrogation/Data/NPCProfile.cs",
    "LobbyCaseRegistry": "Game/Lobby/Data/LobbyCaseRegistry.cs",
    "LobbyCaseEntryData": "Game/Lobby/Data/LobbyCaseEntryData.cs",
    "MariusLineSet": "Game/Lobby/Data/MariusLineSet.cs",
    "PromptAsset": "Game/Prompts/Data/PromptAsset.cs",
    "ReconstructionPuzzle": "Game/Reconstruction/Data/ReconstructionPuzzle.cs",
    "RuneShard": "Game/Shards/Data/RuneShard.cs",
    "RuneShardCatalog": "Game/Shards/Data/RuneShardCatalog.cs",
    "ShardLoadoutConfig": "Game/Shards/Data/ShardLoadoutConfig.cs",
    "ShardSynergyData": "Game/Shards/Data/ShardSynergyData.cs",
}

# Unity MonoBehaviour script file name -> Godot class, for m_Script lookups.
UNITY_SCRIPT_CLASS = {
    "CaseData": "CaseData", "DetectiveCommunicatorConfig": "DetectiveCommunicatorConfig",
    "HelpToken": "HelpToken", "NPCProfile": "NPCProfile", "LobbyCaseRegistry": "LobbyCaseRegistry",
    "MariusLineSet": "MariusLineSet", "PromptAsset": "PromptAsset",
    "ReconstructionPuzzle": "ReconstructionPuzzle", "RuneShard": "RuneShard",
    "RuneShardCatalog": "RuneShardCatalog", "ShardLoadoutConfig": "ShardLoadoutConfig",
}

S = ""  # empty-string default

FIELDS = {
    "RuneShard": [
        ("_runeId", "RuneId", "str", S), ("_displayName", "DisplayName", "str", S),
        ("_ancestralWord", "AncestralWord", "str", S), ("_bajoDialecto", "BajoDialecto", "str", S),
        ("_category", "Category", "enum", 0), ("_rarity", "Rarity", "enum", 0),
        ("_initialState", "InitialState", "enum", 0), ("_grammarTag", "GrammarTag", "str", S),
        ("_topicTag", "TopicTag", "str", S), ("_factionTag", "FactionTag", "str", S),
        ("_powerLevel", "PowerLevel", "int", 1), ("_description", "Description", "str", S),
    ],
    "NPCProfile": [
        ("_npcId", "NpcId", "str", S), ("_displayName", "DisplayName", "str", S),
        ("_role", "Role", "enum", 0), ("_factionTag", "FactionTag", "str", S),
        ("_portrait", "Portrait", "sprite", None), ("_disposition", "Disposition", "enum", 1),
        ("_baseTension", "BaseTension", "float", 0.0),
        ("_startingCooperation", "StartingCooperation", "float", 0.5),
        ("_grammarFocus", "GrammarFocus", "str", S), ("_systemPromptAsset", "SystemPromptAsset", "ref", None),
        ("_systemPrompt", "LegacySystemPrompt", "str", S), ("_shortBio", "ShortBio", "str", S),
        ("_rewardShards", "RewardShards", "refs:RuneShard", []),
    ],
    "PromptAsset": [
        ("_promptId", "PromptId", "str", S), ("_purpose", "Purpose", "str", S),
        ("_template", "Template", "str", S), ("_dtoName", "DtoName", "str", S),
        ("_difficulty", "Difficulty", "str", S), ("_theme", "Theme", "str", S),
        ("_grammarFocus", "GrammarFocus", "str", S), ("_fewShots", "FewShots", "strs", []),
    ],
    "HelpToken": [
        ("_word", "Word", "str", S), ("_tokenType", "TokenType", "enum", 0),
        ("_description", "Description", "str", S),
    ],
    "CaseData": [
        ("_caseId", "CaseId", "str", S), ("_title", "Title", "str", S),
        ("_difficulty", "Difficulty", "enum", 0), ("_locationId", "LocationId", "str", S),
        ("_factionTag", "FactionTag", "str", S), ("_briefing", "Briefing", "str", S),
        ("_briefingSpanish", "BriefingSpanish", "str", S), ("_truth", "Truth", "str", S),
        ("_prerequisites", "Prerequisites", "refs:CaseData", []),
        ("_worldSceneName", "WorldSceneName", "str", S),
        ("_availableShards", "AvailableShards", "refs:RuneShard", []),
        ("_requiredShards", "RequiredShards", "refs:RuneShard", []),
        ("_npcs", "Npcs", "refs:NPCProfile", []),
        ("_objectives", "Objectives", "subs:CaseObjectiveData", []),
        ("_endings", "Endings", "subs:CaseEndingData", []),
        ("_coverArt", "CoverArt", "sprite", None), ("_lockedTeaser", "LockedTeaser", "str", S),
    ],
    "CaseObjectiveData": [
        ("_objectiveId", "ObjectiveId", "str", S), ("_type", "Type", "enum", 0),
        ("_title", "Title", "str", S), ("_description", "Description", "str", S),
        ("_reconstructionPuzzle", "ReconstructionPuzzle", "ref", None),
    ],
    "CaseEndingData": [
        ("_endingId", "EndingId", "str", S), ("_title", "Title", "str", S), ("_summary", "Summary", "str", S),
    ],
    "LobbyCaseRegistry": [("_cases", "Cases", "subs:LobbyCaseEntryData", [])],
    "LobbyCaseEntryData": [
        ("CaseData", "CaseData", "ref", None), ("AlwaysAvailable", "AlwaysAvailable", "bool", False),
    ],
    "MariusLineSet": [
        ("_firstVisit", "FirstVisit", "strs", []), ("_caseInProgress", "CaseInProgress", "strs", []),
        ("_afterCase", "AfterCase", "strs", []), ("_allCasesDone", "AllCasesDone", "strs", []),
    ],
    "RuneShardCatalog": [("_shards", "Shards", "refs:RuneShard", [])],
    "ShardLoadoutConfig": [
        ("_ramCapacity", "RamCapacity", "int", 6), ("_commonCost", "CommonCost", "int", 1),
        ("_rareCost", "RareCost", "int", 2), ("_epicCost", "EpicCost", "int", 3),
        ("_synergies", "Synergies", "subs:ShardSynergyData", []),
    ],
    "ShardSynergyData": [
        ("_synergyId", "SynergyId", "str", S), ("_tag", "Tag", "str", S),
        ("_minEquipped", "MinEquipped", "int", 0), ("_title", "Title", "str", S),
        ("_promptHint", "PromptHint", "str", S), ("_npcFactions", "NpcFactions", "strs", []),
        ("_startingCooperationBonus", "StartingCooperationBonus", "float", 0.0),
        ("_penaltyReduction", "PenaltyReduction", "float", 0.0),
    ],
    "ReconstructionPuzzle": [
        ("_puzzleId", "PuzzleId", "str", S), ("_title", "Title", "str", "Reconstrucción de escena"),
        ("_instruction", "Instruction", "str",
         "Ordena las palabras para que la simulación reproduzca lo que pasó."),
        ("_targetSentence", "TargetSentence", "str", S), ("_acceptedVariants", "AcceptedVariants", "strs", []),
        ("_trapWords", "TrapWords", "strs", []), ("_keepFirstWordCase", "KeepFirstWordCase", "bool", False),
        ("_grammarTag", "GrammarTag", "str", S), ("_timeLimitSeconds", "TimeLimitSeconds", "float", 60.0),
        ("_maxAttempts", "MaxAttempts", "int", 3), ("_successText", "SuccessText", "str", S),
        ("_relatedShards", "RelatedShards", "refs:RuneShard", []),
    ],
    "DetectiveCommunicatorConfig": [
        ("_hintsPerCase", "HintsPerCaseRaw", "int", 3), ("_persona", "PersonaRaw", "str", PERSONA),
        ("_outOfHintsLine", "OutOfHintsLine", "str",
         "Marius: Ya no te quedan consultas en este caso. Confía en tus módulos y en lo que escaneaste."),
        ("_offlineLine", "OfflineLine", "str", "Marius no responde: el modelo de lenguaje todavía no está listo."),
        ("_busyLine", "BusyLine", "str", "Marius está ocupado. Espera a que termine la respuesta anterior."),
        ("_quickQuestions", "QuickQuestions", "subs:DetectiveQuickQuestionData", []),
    ],
    "DetectiveQuickQuestionData": [
        ("_label", "Label", "str", S), ("_question", "Question", "str", S), ("_kind", "Kind", "enum", 0),
    ],
}

# C# enum member order, for values the seeders write by name.
ENUMS = {
    "RuneShardCategory": ["Verb", "Noun", "Adjective", "Adverb", "Phrase", "Quantity", "Protocol"],
    "RuneShardRarity": ["Common", "Rare", "Epic"],
    "NPCRole": ["Detective", "Suspect", "Witness", "Gatekeeper", "Companion", "Antagonist"],
    "NPCDisposition": ["Friendly", "Neutral", "Suspicious", "Hostile"],
    "CaseDifficulty": ["Tutorial", "Easy", "Medium", "Hard"],
    "CaseObjectiveType": ["Briefing", "ScanShard", "InterrogateNpc", "ReconstructScene", "MakeDecision", "Report"],
    "DetectiveQuestionKind": ["NextStep", "Vocabulary", "Grammar", "Free"],
}


def enum_value(qualified):
    """'RuneShardRarity.Epic' -> 2."""
    enum, member = qualified.split(".")[-2:]
    return ENUMS[enum].index(member)
