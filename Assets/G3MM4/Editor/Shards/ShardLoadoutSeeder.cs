using System.Collections.Generic;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Shards
{
    /// <summary>
    /// Creates or refreshes the two assets the Lobby loadout needs:
    /// <c>RuneShardCatalog.asset</c> (every RuneShard under
    /// <c>Assets/Gemma/Data/RuneShards</c>) and <c>ShardLoadoutConfig.asset</c>
    /// (RAM, costs and default synergies). Re-running refreshes the catalog
    /// and keeps any config values edited by hand. GUIDs are preserved.
    /// </summary>
    public static class ShardLoadoutSeeder
    {
        internal const string Folder = "Assets/Gemma/Data/Shards";
        internal const string CatalogPath = Folder + "/RuneShardCatalog.asset";
        internal const string ConfigPath = Folder + "/ShardLoadoutConfig.asset";
        private const string ShardsRoot = "Assets/Gemma/Data/RuneShards";

        [MenuItem("G3MM4/Data/Seed Shard Loadout")]
        public static void Seed()
        {
            EnsureFolder();
            SeedCatalog();
            AssetDatabase.SaveAssets();
            SeedConfig();
            AssetDatabase.SaveAssets();
        }

        private static void SeedCatalog()
        {
            var shards = new List<RuneShard>();
            if (AssetDatabase.IsValidFolder(ShardsRoot))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:RuneShard", new[] { ShardsRoot }))
                {
                    var shard = AssetDatabase.LoadAssetAtPath<RuneShard>(AssetDatabase.GUIDToAssetPath(guid));
                    if (shard != null) shards.Add(shard);
                }
            }
            shards.Sort((a, b) => string.CompareOrdinal(a.RuneId, b.RuneId));

            var catalog = LoadOrCreate<RuneShardCatalog>(CatalogPath, out bool created);
            var so = new SerializedObject(catalog);
            var list = so.FindProperty("_shards");
            list.arraySize = shards.Count;
            for (int i = 0; i < shards.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = shards[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Finish(catalog, CatalogPath, created);
            Debug.Log($"[ShardLoadoutSeeder] Catalog {(created ? "created" : "updated")} with {shards.Count} shard(s).");
        }

        private static void SeedConfig()
        {
            var config = LoadOrCreate<ShardLoadoutConfig>(ConfigPath, out bool created);
            if (!created)
            {
                int filled = FillMissingEffects(config);
                Debug.Log(filled > 0
                    ? $"[ShardLoadoutSeeder] Config already exists — added interrogation effects to {filled} default synergy(ies); other values left as is."
                    : "[ShardLoadoutSeeder] Config already exists — left as is.");
                return;
            }

            var so = new SerializedObject(config);
            so.FindProperty("_ramCapacity").intValue = 6;
            so.FindProperty("_commonCost").intValue = 1;
            so.FindProperty("_rareCost").intValue = 2;
            so.FindProperty("_epicCost").intValue = 3;

            var synergies = DefaultSynergies();
            var list = so.FindProperty("_synergies");
            list.arraySize = synergies.Length;
            for (int i = 0; i < synergies.Length; i++)
            {
                var el = list.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("_synergyId").stringValue = synergies[i].SynergyId;
                el.FindPropertyRelative("_tag").stringValue = synergies[i].Tag;
                el.FindPropertyRelative("_minEquipped").intValue = synergies[i].MinEquipped;
                el.FindPropertyRelative("_title").stringValue = synergies[i].Title;
                el.FindPropertyRelative("_promptHint").stringValue = synergies[i].PromptHint;
                WriteEffects(el, synergies[i]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Finish(config, ConfigPath, true);
            Debug.Log($"[ShardLoadoutSeeder] Config created with {synergies.Length} synergies.");
        }

        // GDD §5.5: corporate → corporate servers, street → bars and alleys.
        // Street needs only one shard because the game has a single street shard so far.
        // NPC factions are the exact FactionTag values of the NPCProfile assets:
        // Aegis-7 and Eidolon-404 live in the hotel (Case 01), Dr. Solace works the
        // Meridian clinic (Case 02), Kade, Ori-8 and Marius are Substrate locals.
        internal static ShardSynergy[] DefaultSynergies() => new[]
        {
            new ShardSynergy("syn_corporate", "corporate", 2, "Jerga corporativa",
                "G3MM4 handles corporate and legal English with ease; corporate staff and systems treat her as someone who belongs in their offices.",
                new[] { "conclave_vida_sintetica" }, 0.10f, 0f),
            new ShardSynergy("syn_medical", "medical", 2, "Vocabulario clínico",
                "G3MM4 understands clinical vocabulary; medical staff explain procedures and side effects to her more openly.",
                new[] { "conclave_vida_sintetica" }, 0.05f, 0.25f),
            new ShardSynergy("syn_hotel", "hotel", 2, "Protocolo de hotel",
                "G3MM4 knows hotel booking and service vocabulary; hotel staff answer her like a trusted guest.",
                new[] { "Order of Cenit-Script", "Illegal Companion AI" }, 0.10f, 0.20f),
            new ShardSynergy("syn_street", "street", 1, "Calle",
                "G3MM4 knows street slang; people in bars, ports and alleys talk to her less guardedly.",
                new[] { "mercado_negro_substrato", "los_sin_gremio", "Substrate" }, 0f, 0.35f),
        };

        private static void WriteEffects(SerializedProperty element, ShardSynergy synergy)
        {
            var factions = element.FindPropertyRelative("_npcFactions");
            factions.arraySize = synergy.NpcFactions.Length;
            for (int i = 0; i < synergy.NpcFactions.Length; i++)
                factions.GetArrayElementAtIndex(i).stringValue = synergy.NpcFactions[i];
            element.FindPropertyRelative("_startingCooperationBonus").floatValue = synergy.StartingCooperationBonus;
            element.FindPropertyRelative("_penaltyReduction").floatValue = synergy.PenaltyReduction;
        }

        // Configs seeded before effects existed: fill only default synergies that have no effect yet.
        private static int FillMissingEffects(ShardLoadoutConfig config)
        {
            var so = new SerializedObject(config);
            var list = so.FindProperty("_synergies");
            int filled = 0;
            foreach (var synergy in DefaultSynergies())
            {
                for (int i = 0; i < list.arraySize; i++)
                {
                    var el = list.GetArrayElementAtIndex(i);
                    if (el.FindPropertyRelative("_synergyId").stringValue != synergy.SynergyId) continue;
                    bool empty = el.FindPropertyRelative("_npcFactions").arraySize == 0
                        && el.FindPropertyRelative("_startingCooperationBonus").floatValue <= 0f
                        && el.FindPropertyRelative("_penaltyReduction").floatValue <= 0f;
                    if (!empty) break;
                    WriteEffects(el, synergy);
                    filled++;
                    break;
                }
            }
            if (filled > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config);
            }
            return filled;
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            created = existing == null;
            return existing != null ? existing : ScriptableObject.CreateInstance<T>();
        }

        private static void Finish(Object asset, string path, bool created)
        {
            if (created) AssetDatabase.CreateAsset(asset, path);
            else EditorUtility.SetDirty(asset);
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma"))
                AssetDatabase.CreateFolder("Assets", "Gemma");
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Data"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Data");
            AssetDatabase.CreateFolder("Assets/Gemma/Data", "Shards");
        }
    }
}
