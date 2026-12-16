using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// Fills the Case03 <see cref="CaseData"/> SerializedObject from the
    /// pinned design. Uses SerializedProperty to preserve any manual
    /// designer tweaks that would otherwise be lost on a full-replace,
    /// while still guaranteeing every canonical field is present.
    /// </summary>
    internal static class Case03SeederCaseData
    {
        internal const string CaseAssetPath = "Assets/Gemma/Data/Cases/Case03_RoboDistritoVapor.asset";
        internal const string PrerequisitePath = "Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset";

        internal static void PopulateSerialized(SerializedObject so)
        {
            // Structural fields — always source-of-truth from the seeder.
            so.FindProperty("_caseId").stringValue     = "case03_robo_distrito_vapor";
            so.FindProperty("_title").stringValue      = "The Steam District Heist";
            so.FindProperty("_difficulty").enumValueIndex = (int)CaseDifficulty.Medium;
            so.FindProperty("_locationId").stringValue = "steam_district_seven_cauldrons";
            so.FindProperty("_factionTag").stringValue = "forjadores_de_vapor";
            so.FindProperty("_worldSceneName").stringValue = "Case03Test";

            // Narrative text — preserve designer edits: only write when empty.
            AssignIfEmpty(so.FindProperty("_briefing"),
                "Kade was right about one thing: someone big is shopping in the Substrate. A frightened clerk at the Seven Cauldrons Foundry, the Steam Guild furnace where the Order sends every defective automaton to be melted, slipped Marius an anonymous scale ticket. Forty units went in last month; the furnace only melted the weight of twenty-six. Someone is buying discarded chassis before they reach the fire, and G3MM4 came out of that same Iron Dump. Scan the weigh-station ledger and the slag gate, question the foreman, the clerk and a scrap buyer nobody has seen before, and decide whether to shut the furnace down or follow the missing chassis.");
            AssignIfEmpty(so.FindProperty("_briefingSpanish"),
                "Kade tenía razón en algo: alguien grande está comprando en el Substrato. Una empleada asustada de la Fundición de las Siete Calderas, el horno del Gremio de Vapor donde la Orden manda a fundir a todo autómata defectuoso, le pasó a Marius un recibo anónimo de la báscula. El mes pasado entraron cuarenta unidades y el horno solo fundió el peso de veintiséis. Alguien compra chasis descartados antes de que lleguen al fuego, y G3MM4 salió de ese mismo Vertedero. Escanea el libro de registro y la compuerta de escoria, interroga al capataz, a la empleada y a un comprador de chatarra que nadie conoce, y decide si cierras el horno o sigues a los chasis perdidos.");
            AssignIfEmpty(so.FindProperty("_truth"),
                "For eight months Foreman Brask Holloway has signed fourteen chassis as 'melted' and sold them to a buyer account called ASH-0. The buyer is the Shatter-Hand: their Breaker, Cinder Vale, collects the carts at the slag gate every ninth night and takes them to a hidden workshop where silenced golems are assembled with obedience firmware. The encrypted buyer manifest lists a reservation for a chassis from the Iron Dump dated three hours before Marius found G3MM4.");

            SetPrerequisitesStrict(so, new[] { PrerequisitePath });

            SetShardArray(so, "_availableShards", AllShardStems());
            SetShardArray(so, "_requiredShards", RequiredShardStems());
            SetNpcArray(so, "_npcs", NpcStems());

            PopulateObjectives(so);
            PopulateEndings(so);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static string[] RequiredShardStems() => new[]
        {
            "case03_ledger", "case03_discrepancy", "case03_serial_number",
            "case03_must_have", "case03_shatter_manifest"
        };

        internal static string[] NpcStems() => new[]
        {
            "Brask_Holloway", "Nim_Tallow", "Cinder_Vale"
        };

        private static void AssignIfEmpty(SerializedProperty prop, string value)
        {
            if (prop == null) return;
            if (string.IsNullOrWhiteSpace(prop.stringValue))
                prop.stringValue = value;
        }

        internal static string[] AllShardStems() => new[]
        {
            "case03_ledger","case03_tonnage","case03_discrepancy","case03_already",
            "case03_yet","case03_since","case03_furnace","case03_melt",
            "case03_scrap","case03_serial_number","case03_shipment",
            "case03_must_have","case03_slag_gate","case03_shatter_manifest"
        };

        /// <summary>
        /// Writes prerequisites but throws if any asset is missing. Prevents
        /// the silent-null-prereq bug where LobbyCaseRegistry treats null
        /// entries as "satisfied" and unlocks the case immediately.
        /// </summary>
        private static void SetPrerequisitesStrict(SerializedObject so, string[] paths)
        {
            var loaded = new List<CaseData>(paths.Length);
            var missing = new List<string>();
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<CaseData>(path);
                if (asset == null) missing.Add(path);
                else loaded.Add(asset);
            }
            if (missing.Count > 0)
                throw new System.IO.FileNotFoundException(
                    $"[Case03Seeder] Prerequisite CaseData asset(s) not found: {string.Join(", ", missing)}. Aborting seed to avoid publishing a case with silently-null prerequisites.");

            var prop = so.FindProperty("_prerequisites");
            prop.arraySize = loaded.Count;
            for (int i = 0; i < loaded.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = loaded[i];
        }

        private static void SetShardArray(SerializedObject so, string fieldName, IList<string> stems)
        {
            var prop = so.FindProperty(fieldName);
            prop.arraySize = stems.Count;
            for (int i = 0; i < stems.Count; i++)
            {
                var shard = AssetDatabase.LoadAssetAtPath<RuneShard>(
                    $"{Case03Seeder.RunesFolder}/{stems[i]}.asset");
                prop.GetArrayElementAtIndex(i).objectReferenceValue = shard;
            }
        }

        private static void SetNpcArray(SerializedObject so, string fieldName, IList<string> stems)
        {
            var prop = so.FindProperty(fieldName);
            prop.arraySize = stems.Count;
            for (int i = 0; i < stems.Count; i++)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NPCProfile>(
                    $"{Case03Seeder.NpcsFolder}/{stems[i]}.asset");
                prop.GetArrayElementAtIndex(i).objectReferenceValue = npc;
            }
        }

        private static void PopulateObjectives(SerializedObject so)
        {
            var prop = so.FindProperty("_objectives");
            var items = new (string id, CaseObjectiveType type, string title, string desc)[]
            {
                ("obj_briefing",            CaseObjectiveType.Briefing,       "Listen to Marius",
                    "Marius shows the anonymous scale ticket: forty units in, the weight of twenty-six melted. G3MM4 came out of the same Iron Dump. Rule: you are a broken unit looking for scrap work, not a detective."),
                ("obj_scan_ledger",         CaseObjectiveType.ScanShard,      "Scan the weigh-station ledger",
                    "The brass-bound ledger and the scale beside it. Yields LEDGER, TONNAGE, DISCREPANCY, ALREADY, YET and SINCE; one note on the scale housing yields MUST HAVE."),
                ("obj_scan_slag_gate",      CaseObjectiveType.ScanShard,      "Scan the slag gate",
                    "Furnace Three and the unguarded service exit behind it. Yields FURNACE, MELT, SERIAL NUMBER, SHIPMENT, SLAG GATE, and the encrypted SHATTER MANIFEST."),
                ("obj_interrogate_cinder",  CaseObjectiveType.InterrogateNpc, "Question the scrap buyer",
                    "Cinder Vale hides behind speculation. Corner him with a correct 'must have' deduction tied to evidence; at cooperation 0.7 he admits that 'the hand' collects chassis every ninth night."),
                ("obj_interrogate_holloway",CaseObjectiveType.InterrogateNpc, "Pin down Foreman Holloway",
                    "Holloway answers in the present perfect with no dates. Force him into the past simple with finished time expressions; at cooperation 0.8 he admits selling fourteen chassis to ASH-0."),
                ("obj_decide_ending",       CaseObjectiveType.MakeDecision,   "Choose what happens to the furnace",
                    "Report the foundry to the Guild auditors and the Order (Cold Furnace) or let the last cart leave with a tracer rune hidden in a chassis (Follow the Ash).")
            };

            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var el = prop.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("_objectiveId").stringValue = items[i].id;
                el.FindPropertyRelative("_type").enumValueIndex     = (int)items[i].type;
                el.FindPropertyRelative("_title").stringValue       = items[i].title;
                el.FindPropertyRelative("_description").stringValue = items[i].desc;
            }
        }

        private static void PopulateEndings(SerializedObject so)
        {
            var prop = so.FindProperty("_endings");
            var items = new (string id, string title, string summary)[]
            {
                ("cold_furnace", "Cold Furnace",
                    "G3MM4 sends the ledger, the scale ticket and the serial numbers to the Guild auditors and the Order. Holloway is arrested and the foundry is sealed; the remaining chassis are melted under inspection. The buyer account ASH-0 closes that same night and Cinder Vale disappears. The Order confiscates the encrypted manifest, but Marius copied the first page. Nim keeps her job and the Guild owes G3MM4 a favor."),
                ("follow_the_ash", "Follow the Ash",
                    "G3MM4 writes a tracer rune into the memory crystal of one chassis, phrased in Holloway's own ledger English so the buyer's checks pass, and lets the last cart leave. The trail ends at a workshop under the Iron Dump where Marius sees golems with red-static visors. Eleven units are reprogrammed before anyone can act, Nim is fired as a scapegoat, and the Shatter-Hand marks G3MM4 as a harvest they still mean to collect.")
            };

            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var el = prop.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("_endingId").stringValue = items[i].id;
                el.FindPropertyRelative("_title").stringValue    = items[i].title;
                el.FindPropertyRelative("_summary").stringValue  = items[i].summary;
            }
        }
    }
}
