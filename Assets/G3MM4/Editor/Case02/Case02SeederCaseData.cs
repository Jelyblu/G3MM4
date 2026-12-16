using System.Collections.Generic;
using G3MM4.Editor.Reconstruction;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// Fills the Case02 <see cref="CaseData"/> SerializedObject from the
    /// pinned design. Uses SerializedProperty to preserve any manual
    /// designer tweaks that would otherwise be lost on a full-replace,
    /// while still guaranteeing every canonical field is present.
    /// </summary>
    internal static class Case02SeederCaseData
    {
        internal static void PopulateSerialized(SerializedObject so)
        {
            // Structural fields — always source-of-truth from the seeder.
            so.FindProperty("_caseId").stringValue     = "case02_ecos_en_la_carne";
            so.FindProperty("_title").stringValue      = "Echoes in the Flesh";
            so.FindProperty("_difficulty").enumValueIndex = (int)CaseDifficulty.Medium;
            so.FindProperty("_locationId").stringValue = "sector7_silk_loom";
            so.FindProperty("_factionTag").stringValue = "conclave_vida_sintetica";
            so.FindProperty("_worldSceneName").stringValue = "Case02Test";

            // Narrative text — preserve designer edits: only write when empty.
            AssignIfEmpty(so.FindProperty("_briefing"),
                "Two weeks after Room 404 Marius takes on a client who pays in favors, not crystal. Tessa, a Substrate mechanic, says her sister Ori-8 — a translator-golem — walked into a bio-alchemy clinic called the Silk Loom for a 'routine tuning' and came back mute in Spanish, speaking only in the past tense. Infiltrate as a broken unit, scan the lab, crack Dr. Solace's procedural courtesy, and decide whether to expose the Conclave to the Order or burn the Loom from the inside.");
            AssignIfEmpty(so.FindProperty("_briefingSpanish"),
                "Dos semanas después de la Habitación 404, Marius acepta un cliente que paga con favores, no con cristal. Tessa, mecánica del Substrato, cuenta que su hermana Ori-8, una gólem traductora, entró a una clínica de bioalquimia llamada el Telar de Seda para un 'ajuste de rutina' y volvió muda en español, hablando solo en pasado. Infíltrate como unidad averiada, escanea el laboratorio, rompe la cortesía clínica de la Dra. Solace y decide si expones al Cónclave ante la Orden o quemas el Telar desde adentro.");
            AssignIfEmpty(so.FindProperty("_truth"),
                "The Silk Loom is a bio-alchemy contractor for the Conclave of Synthetic Life. It extracts linguistic modules from impoverished Substrate golems — who sign Ancestral-English consent forms they cannot read — and reinstalls them in imported chassis sold as 'pre-trained multilingual servants' to Cénit-Script households. The same supply chain once fed the production line that assembled G3MM4.");

            SetPrerequisitesStrict(so, new[] { "Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset" });

            SetShardArray(so, "_availableShards", AllShardStems());
            SetShardArray(so, "_requiredShards", new[] {
                "case02_consent", "case02_waiver", "case02_undergo",
                "case02_vitals", "case02_protocol_delta"
            });
            SetNpcArray(so, "_npcs", new[] {
                "Dr_Solace_Verrin", "Ori-8", "Kade_Filament"
            });

            PopulateObjectives(so);
            PopulateEndings(so);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignIfEmpty(SerializedProperty prop, string value)
        {
            if (prop == null) return;
            if (string.IsNullOrWhiteSpace(prop.stringValue))
                prop.stringValue = value;
        }

        private static string[] AllShardStems() => new[]
        {
            "case02_scalpel","case02_consent","case02_waiver","case02_undergo",
            "case02_hereby","case02_be_advised","case02_whereas","case02_numb",
            "case02_vitals","case02_side_effect","case02_blackout",
            "case02_biometric_lock","case02_cold_storage","case02_protocol_delta"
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
                    $"[Case02Seeder] Prerequisite CaseData asset(s) not found: {string.Join(", ", missing)}. Aborting seed to avoid publishing a case with silently-null prerequisites.");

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
                    $"{Case02Seeder.RunesFolder}/{stems[i]}.asset");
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
                    $"{Case02Seeder.NpcsFolder}/{stems[i]}.asset");
                prop.GetArrayElementAtIndex(i).objectReferenceValue = npc;
            }
        }

        private static void PopulateObjectives(SerializedObject so)
        {
            var prop = so.FindProperty("_objectives");
            var items = new (string id, CaseObjectiveType type, string title, string desc)[]
            {
                ("obj_briefing",           CaseObjectiveType.Briefing,        "Listen to Marius",
                    "Marius connects the crow-drone from his lab and explains the Ori-8 case, revealing the ILLEGAL SURGERY shard from Case01 pointed here. Rule: do not reveal you are an Inquisitor model inside the Loom."),
                ("obj_scan_contract",      CaseObjectiveType.ScanShard,       "Scan the discarded consent",
                    "A stained bio-alchemy contract in the outer dumpster, written entirely in Ancestral English. Yields CONSENT, HEREBY, WHEREAS, WAIVER shards."),
                ("obj_scan_tray",          CaseObjectiveType.ScanShard,       "Scan the surgical tray",
                    "A brass tray in the sterilization annex contains memory-crystal fragments and labeled vials. Yields SCALPEL, UNDERGO, SIDE EFFECT, VITALS, PROTOCOL DELTA."),
                ("obj_interrogate_kade",   CaseObjectiveType.InterrogateNpc,  "Interrogate Kade Filament at La Válvula",
                    "Kade speaks in conditionals. Corner him with a well-formed second conditional to force a specific offer; at cooperation 0.7 he names Dr. Solace and the Cénit-Script buyers."),
                ("obj_interrogate_solace", CaseObjectiveType.InterrogateNpc,  "Crack Dr. Solace's protocol",
                    "Solace speaks in the passive voice to avoid being the subject of her crimes. Force her passives into active voice using BioTech vocabulary. At cooperation 0.85 she admits donors cannot read their contracts."),
                ("obj_reconstruct_extraction", CaseObjectiveType.ReconstructScene, "Reconstruct the extraction",
                    "Solace only says 'The module was removed.' Rebuild the scene in active voice so the hologram shows who removed Ori-8's Spanish module."),
                ("obj_decide_ending",      CaseObjectiveType.MakeDecision,    "Choose the Loom's fate",
                    "Send evidence to the Order (Sterile Ledger) or compile a runa-virus in BioTech jargon to overload the Loom's firewalls and free the remaining victims (Wire the Loom).")
            };

            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var el = prop.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("_objectiveId").stringValue = items[i].id;
                el.FindPropertyRelative("_type").enumValueIndex     = (int)items[i].type;
                el.FindPropertyRelative("_title").stringValue       = items[i].title;
                el.FindPropertyRelative("_description").stringValue = items[i].desc;
                el.FindPropertyRelative("_reconstructionPuzzle").objectReferenceValue =
                    items[i].type == CaseObjectiveType.ReconstructScene ? ReconstructionPuzzleSeeder.LoadCase02() : null;
            }
        }

        private static void PopulateEndings(SerializedObject so)
        {
            var prop = so.FindProperty("_endings");
            var items = new (string id, string title, string summary)[]
            {
                ("sterile_ledger", "Sterile Ledger",
                    "G3MM4 leaks the evidence to the Tribunal of the Word via an anonymous Aegis-9 Inquisitor. Dr. Solace is arrested in 48 hours; BioTech dumps her as a rogue contractor and the Loom reopens under another name in a nearby sector. Ori-8 is not repaired. G3MM4 gains a rare COMPLIANCE reputation shard but loses access to Kade and half the Substrate network."),
                ("wire_the_loom", "Wire the Loom",
                    "G3MM4 uses CONSENT, WAIVER, ESSENCE, EXTRACTION shards against the system — compiling a runa-virus in pure BioTech jargon that the Loom's firewall executes as internal protocol. Post-op golems are freed; Ori-8 recovers fragmented Spanish. The Conclave marks G3MM4 as an 'active anomaly' with a silent-reclamation order.")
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
