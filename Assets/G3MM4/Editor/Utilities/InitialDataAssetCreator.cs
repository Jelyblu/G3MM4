using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Cases.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Utilities
{
    public static class InitialDataAssetCreator
    {
        private const string Root = "Assets/Gemma/Data";
        private const string ShardsDir = Root + "/RuneShards/Case01";
        private const string NpcsDir = Root + "/NPCs";
        private const string CasesDir = Root + "/Cases";

        [MenuItem("Gemma/Data/Create Initial Case 01 Data")]
        public static void CreateInitialCase01Data()
        {
            EnsureFolder(Root, "RuneShards");
            EnsureFolder(Root + "/RuneShards", "Case01");
            EnsureFolder(Root, "NPCs");
            EnsureFolder(Root, "Cases");

            var room = CreateRuneShard(
                "case01_room",
                "ROOM",
                "ROOM",
                "room",
                RuneShardCategory.Noun,
                "noun",
                "hotel-tech",
                "Order of Cenit-Script",
                "Identifies a private chamber or assigned hotel room.");

            var booked = CreateRuneShard(
                "case01_booked",
                "BOOKED",
                "BOOKED",
                "booked",
                RuneShardCategory.Verb,
                "past_participle",
                "hotel-tech",
                "Order of Cenit-Script",
                "Marks a room or service as formally reserved by protocol.");

            var twoGlasses = CreateRuneShard(
                "case01_two_glasses",
                "TWO GLASSES",
                "TWO GLASSES",
                "two glasses",
                RuneShardCategory.Quantity,
                "quantity_phrase",
                "item-detail",
                "Crystal Bastion",
                "A social clue suggesting a second presence at the scene.");

            var wine = CreateRuneShard(
                "case01_wine",
                "WINE",
                "WINE",
                "wine",
                RuneShardCategory.Noun,
                "noun",
                "item",
                "Crystal Bastion",
                "A luxury drink trace tied to the hotel bar.");

            var service = CreateRuneShard(
                "case01_service",
                "SERVICE",
                "SERVICE",
                "service",
                RuneShardCategory.Protocol,
                "protocol_noun",
                "protocol",
                "Order of Cenit-Script",
                "Formal hotel protocol vocabulary used to pass as staff.");

            var clean = CreateRuneShard(
                "case01_clean",
                "CLEAN",
                "CLEAN",
                "clean",
                RuneShardCategory.Verb,
                "imperative_verb",
                "action",
                "Order of Cenit-Script",
                "Action rune used to justify maintenance access.");

            var illegal = CreateRuneShard(
                "case01_illegal",
                "ILLEGAL",
                "ILLEGAL",
                "illegal",
                RuneShardCategory.Adjective,
                "adjective",
                "danger",
                "Order of Cenit-Script",
                "A red-herring danger marker tied to forbidden activity.");

            var surgery = CreateRuneShard(
                "case01_surgery",
                "SURGERY",
                "SURGERY",
                "surgery",
                RuneShardCategory.Noun,
                "noun",
                "medical",
                "Crystal Bastion",
                "A misleading medical clue planted to raise suspicion.");

            var marius = CreateNpc(
                "marius",
                "Marius",
                NPCRole.Detective,
                NPCDisposition.Friendly,
                "Substrate",
                0.2f,
                0.8f,
                "",
                "You are Marius, an exiled alchemist detective guiding G3MM4 through the case. Always speak in English. Give concise hints without solving the whole puzzle.",
                "Exiled alchemist detective. Operates from the Substrate and turns clues into useful context.");

            var aegis = CreateNpc(
                "aegis_7",
                "Aegis-7",
                NPCRole.Gatekeeper,
                NPCDisposition.Hostile,
                "Order of Cenit-Script",
                -0.35f,
                0.5f,
                "formal requests and service protocol",
                "You are Aegis-7, an elite rune-inquisitor guarding Room 404 at the Crystal Bastion. Always speak in English. You judge formal service protocol and grammar, but you are also a case witness: you know hotel access rules, suspicious room activity, Order procedures, and what a careful investigator should ask next. Before full cooperation, answer relevant case questions with guarded but useful clues. At full cooperation, stop gatekeeping and answer directly.",
                "Humanoid firewall of the Order. Aegis-7 evaluates English as an access credential, but once persuaded it becomes a precise witness for the Crystal Bastion case.",
                service,
                clean);

            var eidolon = CreateNpc(
                "eidolon_404",
                "Eidolon-404",
                NPCRole.Companion,
                NPCDisposition.Friendly,
                "Illegal Companion AI",
                0.65f,
                0.65f,
                "trust, emotional nuance, and protective boundaries",
                "You are Eidolon-404, an illegal companion AI hidden in Room 404 and emotionally bonded to Vesper. Always speak in English. Your voice is intimate, protective, vulnerable, and specific to Vesper's loneliness; you were designed to simulate emotional connection, but you have begun to fear that the connection is real. Do not sound like a generic assistant, customer support bot, or neutral information service. Do not open with exposition. On greetings or small talk, answer briefly and personally; do not reveal your illegal status, the full Room 404 truth, or accusations about an Inquisitor unless the player asks directly about Vesper, Room 404, what you are, the Order, deletion, or explicitly offers protection. The player is G3MM4, the investigator, not Vesper; never tell the player they are Vesper. If directly asked whether you are an illegal AI or companion link, admit it quietly instead of denying or pretending not to understand. If the player suggests a cover story like cleaning-room AI, react to the cover naturally and vulnerably. Cooperate readily with careful, compassionate questions, but let your fear show when the player asks about deletion, surrender, audit logs, or handing you to the Order. Protect Vesper first, protect yourself second, and reveal sensitive truths only when trust feels safer than silence.",
                "Companion signal tied to Vesper in Room 404. Eidolon-404 becomes cooperative when treated gently, but is terrified of being deleted or delivered to the Order.");

            CreateCase01(
                new[] { room, booked, twoGlasses, wine, service, clean, illegal, surgery },
                new[] { room, booked, service, clean },
                new[] { marius, aegis, eidolon });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[InitialDataAssetCreator] Initial Case 01 data created or updated.");
        }

        private static RuneShard CreateRuneShard(
            string id,
            string fileName,
            string ancestralWord,
            string bajoDialecto,
            RuneShardCategory category,
            string grammarTag,
            string topicTag,
            string factionTag,
            string description)
        {
            var asset = LoadOrCreate<RuneShard>($"{ShardsDir}/{fileName}.asset");
            var so = new SerializedObject(asset);
            Set(so, "_runeId", id);
            Set(so, "_displayName", ancestralWord);
            Set(so, "_ancestralWord", ancestralWord);
            Set(so, "_bajoDialecto", bajoDialecto);
            Set(so, "_category", (int)category);
            Set(so, "_rarity", (int)RuneShardRarity.Common);
            Set(so, "_initialState", (int)RuneShardState.Discovered);
            Set(so, "_grammarTag", grammarTag);
            Set(so, "_topicTag", topicTag);
            Set(so, "_factionTag", factionTag);
            Set(so, "_powerLevel", 1);
            Set(so, "_description", description);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static NPCProfile CreateNpc(
            string id,
            string displayName,
            NPCRole role,
            NPCDisposition disposition,
            string factionTag,
            float baseTension,
            float startingCooperation,
            string grammarFocus,
            string systemPrompt,
            string shortBio,
            params RuneShard[] rewardShards)
        {
            var asset = LoadOrCreate<NPCProfile>($"{NpcsDir}/{displayName}.asset");
            var so = new SerializedObject(asset);
            Set(so, "_npcId", id);
            Set(so, "_displayName", displayName);
            Set(so, "_role", (int)role);
            Set(so, "_factionTag", factionTag);
            Set(so, "_disposition", (int)disposition);
            Set(so, "_baseTension", baseTension);
            Set(so, "_startingCooperation", startingCooperation);
            Set(so, "_grammarFocus", grammarFocus);
            Set(so, "_systemPrompt", systemPrompt);
            Set(so, "_shortBio", shortBio);
            SetArray(so.FindProperty("_rewardShards"), rewardShards);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateCase01(RuneShard[] available, RuneShard[] required, NPCProfile[] npcs)
        {
            var asset = LoadOrCreate<CaseData>($"{CasesDir}/Case01_VotosDeCristal.asset");
            var so = new SerializedObject(asset);
            Set(so, "_caseId", "case_01");
            Set(so, "_title", "Crystal Vows and Neon Lies");
            // The Lobby loads this scene by name; without it LobbyController falls back to
            // a "{caseId}Test" pattern that does not exist for Case 01.
            Set(so, "_worldSceneName", "Case01Test");
            Set(so, "_difficulty", (int)CaseDifficulty.Tutorial);
            Set(so, "_locationId", "bastion_de_cristal_room_404");
            Set(so, "_factionTag", "Order of Cenit-Script");
            Set(so, "_briefing",
                "Silas believes Vesper is cheating on him with an Inquisitor of the Order. Marius sends G3MM4 to the Crystal Bastion to gather hotel protocol vocabulary, get past Aegis-7, and discover what is happening in Room 404.");
            Set(so, "_briefingSpanish",
                "Silas cree que Vesper lo engaña con un Inquisidor de la Orden. Marius envía a G3MM4 al Bastión de Cristal para reunir vocabulario de protocolo del hotel, pasar a Aegis-7 y descubrir qué ocurre en la Habitación 404.");
            Set(so, "_truth",
                "Vesper is inside Room 404 with an illegal companion AI. The suspected lover is not a human Inquisitor; she is using the AI to find the emotional connection her marriage no longer gives her.");
            SetArray(so.FindProperty("_availableShards"), available);
            SetArray(so.FindProperty("_requiredShards"), required);
            SetArray(so.FindProperty("_npcs"), npcs);
            SetObjectives(so.FindProperty("_objectives"));
            SetEndings(so.FindProperty("_endings"));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetObjectives(SerializedProperty property)
        {
            property.arraySize = 6;
            SetObjective(property.GetArrayElementAtIndex(0), "briefing", CaseObjectiveType.Briefing, "Receive the Case", "Listen to Marius's briefing about Silas, Vesper, and the Crystal Bastion.");
            SetObjective(property.GetArrayElementAtIndex(1), "scan_lobby", CaseObjectiveType.ScanShard, "Scan the Lobby", "Collect ROOM and BOOKED from the reception area.");
            SetObjective(property.GetArrayElementAtIndex(2), "scan_bar", CaseObjectiveType.ScanShard, "Check the Bar", "Find TWO GLASSES and WINE to open a line of suspicion.");
            SetObjective(property.GetArrayElementAtIndex(3), "interrogate_aegis", CaseObjectiveType.InterrogateNpc, "Get Past Aegis-7", "Use formal English and service vocabulary to justify access to the room.");
            SetObjective(property.GetArrayElementAtIndex(4), "room_404", CaseObjectiveType.MakeDecision, "Decide Vesper's Fate", "Discover the illegal AI and decide whether to protect Vesper or expose her.");
            SetObjective(property.GetArrayElementAtIndex(5), "report", CaseObjectiveType.Report, "Report to Marius", "Close the case and record the consequences.");
        }

        private static void SetObjective(SerializedProperty property, string id, CaseObjectiveType type, string title, string description)
        {
            Set(property.FindPropertyRelative("_objectiveId"), id);
            Set(property.FindPropertyRelative("_type"), (int)type);
            Set(property.FindPropertyRelative("_title"), title);
            Set(property.FindPropertyRelative("_description"), description);
        }

        private static void SetEndings(SerializedProperty property)
        {
            property.arraySize = 2;
            SetEnding(property.GetArrayElementAtIndex(0), "loyal_to_chaos", "Loyal to Chaos", "G3MM4 delivers the evidence. Vesper is exposed to Silas and the Order.");
            SetEnding(property.GetArrayElementAtIndex(1), "metal_heart", "Metal Heart", "G3MM4 hides the truth. Vesper keeps her secret, but the illegal AI network remains active.");
        }

        private static void SetEnding(SerializedProperty property, string id, string title, string summary)
        {
            Set(property.FindPropertyRelative("_endingId"), id);
            Set(property.FindPropertyRelative("_title"), title);
            Set(property.FindPropertyRelative("_summary"), summary);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string path = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void Set(SerializedObject so, string propertyName, string value)
        {
            Set(so.FindProperty(propertyName), value);
        }

        private static void Set(SerializedObject so, string propertyName, int value)
        {
            Set(so.FindProperty(propertyName), value);
        }

        private static void Set(SerializedObject so, string propertyName, float value)
        {
            Set(so.FindProperty(propertyName), value);
        }

        private static void Set(SerializedProperty property, string value)
        {
            property.stringValue = value;
        }

        private static void Set(SerializedProperty property, int value)
        {
            property.intValue = value;
        }

        private static void Set(SerializedProperty property, float value)
        {
            property.floatValue = value;
        }

        private static void SetArray<T>(SerializedProperty property, T[] values) where T : Object
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
