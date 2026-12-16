using System.IO;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// Auto-triggers <see cref="Case03Seeder.SeedAll"/> on domain reload
    /// when a marker file exists at Library/g3mm4_seed_case03.trigger.
    /// Used by CI runs that have no open Editor to run the menu in.
    /// The marker is deleted after the first successful run.
    /// </summary>
    /// <summary>Fires when Unity recompiles Editor scripts.</summary>
    internal static class Case03SeederAutoTrigger
    {
        private const string MarkerPath = "Library/g3mm4_seed_case03.trigger";

        [UnityEditor.Callbacks.DidReloadScripts]
        [InitializeOnLoadMethod]
        private static void CheckAndSeed()
        {
            var abs = Path.GetFullPath(MarkerPath);
            if (!File.Exists(abs)) return;
            Debug.Log($"[Case03SeederAutoTrigger] running SeedAll (marker at {abs})");
            try
            {
                Case03Seeder.SeedAll();
                Debug.Log("[Case03SeederAutoTrigger] SeedAll completed OK");
                // Only delete on success — a broken seed should re-run on the
                // next domain reload instead of silently swallowing itself.
                try { File.Delete(abs); } catch { }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Case03SeederAutoTrigger] SeedAll threw; marker preserved for retry: {e}");
            }
        }
    }


    /// <summary>
    /// One-click Editor pipeline that materializes every ScriptableObject
    /// required by Case03 "El Robo en el Distrito de Vapor" from the pinned design in
    /// <c>documentacion/Case03/design.md</c>. Idempotent — re-runs upsert
    /// existing assets so designers can iterate on wording without losing
    /// GUIDs (and therefore without breaking scene references).
    ///
    /// Directory layout:
    ///   Assets/Gemma/Data/RuneShards/Case03/*.asset
    ///   Assets/Gemma/Data/NPCs/Case03/*.asset
    ///   Assets/Gemma/Data/Prompts/Interrogation/Case03/*.asset
    ///   Assets/Gemma/Data/Cases/Case03_RoboDistritoVapor.asset
    /// </summary>
    public static class Case03Seeder
    {
        internal const string RunesFolder   = "Assets/Gemma/Data/RuneShards/Case03";
        internal const string NpcsFolder    = "Assets/Gemma/Data/NPCs/Case03";
        internal const string PromptsFolder = "Assets/Gemma/Data/Prompts/Interrogation/Case03";
        internal const string CasesFolder   = "Assets/Gemma/Data/Cases";

        [MenuItem("G3MM4/Data/Seed Case03 (full)")]
        public static void SeedAll()
        {
            EnsureFolders();

            int shardsCreated = 0, shardsUpdated = 0;
            var shards = Case03SeederShardData.All();
            foreach (var s in shards)
                UpsertShard(s, ref shardsCreated, ref shardsUpdated);
            AssetDatabase.SaveAssets(); // flush so shard GUIDs resolve in later refs

            int promptsCreated = 0, promptsUpdated = 0;
            var prompts = Case03SeederNpcData.PromptDefs();
            foreach (var p in prompts)
                UpsertPrompt(p, ref promptsCreated, ref promptsUpdated);
            AssetDatabase.SaveAssets(); // flush prompts before npcs reference them

            int npcsCreated = 0, npcsUpdated = 0;
            var npcs = Case03SeederNpcData.NpcDefs();
            foreach (var n in npcs)
                UpsertNpc(n, ref npcsCreated, ref npcsUpdated);
            AssetDatabase.SaveAssets(); // flush npcs before case references them

            bool caseCreated = UpsertCase();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Case03Seeder] shards +{shardsCreated}/~{shardsUpdated}, " +
                $"prompts +{promptsCreated}/~{promptsUpdated}, " +
                $"npcs +{npcsCreated}/~{npcsUpdated}, " +
                $"case {(caseCreated ? "created" : "updated")}. See documentacion/Case03/design.md."
            );
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Gemma/Data/RuneShards", "Case03");
            EnsureFolder("Assets/Gemma/Data/NPCs", "Case03");
            EnsureFolder("Assets/Gemma/Data/Prompts", "Interrogation");
            EnsureFolder("Assets/Gemma/Data/Prompts/Interrogation", "Case03");
            EnsureFolder("Assets/Gemma/Data", "Cases");
        }

        private static void EnsureFolder(string parent, string leaf)
        {
            var full = $"{parent}/{leaf}";
            if (AssetDatabase.IsValidFolder(full)) return;
            if (!AssetDatabase.IsValidFolder(parent))
            {
                var above = Path.GetDirectoryName(parent).Replace('\\', '/');
                var here = Path.GetFileName(parent);
                EnsureFolder(above, here);
            }
            var guid = AssetDatabase.CreateFolder(parent, leaf);
            if (string.IsNullOrEmpty(guid))
                throw new System.IO.IOException($"CreateFolder failed for {parent}/{leaf}");
        }

        // ── Upsert helpers ───────────────────────────────────────────────

        private static void UpsertShard(Case03SeederShardData.Def d, ref int created, ref int updated)
        {
            var path = $"{RunesFolder}/{d.ShardId}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<RuneShard>(path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<RuneShard>();
            var so = new SerializedObject(asset);
            so.FindProperty("_runeId").stringValue        = d.ShardId;
            so.FindProperty("_displayName").stringValue   = d.DisplayName;
            so.FindProperty("_ancestralWord").stringValue = d.AncestralWord;
            so.FindProperty("_bajoDialecto").stringValue  = d.BajoDialecto;
            so.FindProperty("_category").enumValueIndex   = (int)d.Category;
            so.FindProperty("_rarity").enumValueIndex     = (int)d.Rarity;
            so.FindProperty("_grammarTag").stringValue    = d.GrammarTag;
            so.FindProperty("_topicTag").stringValue      = d.Topic;
            so.FindProperty("_factionTag").stringValue    = d.Faction;
            so.FindProperty("_description").stringValue   = d.Description;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); created++; }
            else { EditorUtility.SetDirty(asset); updated++; }
        }

        private static void UpsertPrompt(Case03SeederNpcData.PromptDef d, ref int created, ref int updated)
        {
            var path = $"{PromptsFolder}/{d.FileStem}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PromptAsset>(path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<PromptAsset>();
            var so = new SerializedObject(asset);
            so.FindProperty("_promptId").stringValue = d.PromptId;
            so.FindProperty("_purpose").stringValue  = d.Purpose;
            so.FindProperty("_template").stringValue = d.Template;
            so.FindProperty("_dtoName").stringValue  = "InterrogationResponse";
            so.FindProperty("_grammarFocus").stringValue = d.GrammarFocus;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); created++; }
            else { EditorUtility.SetDirty(asset); updated++; }
        }

        private static void UpsertNpc(Case03SeederNpcData.NpcDef d, ref int created, ref int updated)
        {
            var path = $"{NpcsFolder}/{d.FileStem}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<NPCProfile>(path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<NPCProfile>();
            var so = new SerializedObject(asset);
            so.FindProperty("_npcId").stringValue        = d.NpcId;
            so.FindProperty("_displayName").stringValue  = d.DisplayName;
            so.FindProperty("_role").enumValueIndex      = (int)d.Role;
            so.FindProperty("_factionTag").stringValue   = d.FactionTag;
            so.FindProperty("_disposition").enumValueIndex = (int)d.Disposition;
            so.FindProperty("_startingCooperation").floatValue = d.StartingCooperation;
            so.FindProperty("_grammarFocus").stringValue = d.GrammarFocus;
            so.FindProperty("_shortBio").stringValue     = d.ShortBio;

            var prompt = AssetDatabase.LoadAssetAtPath<PromptAsset>(
                $"{PromptsFolder}/{d.PromptFileStem}.asset");
            so.FindProperty("_systemPromptAsset").objectReferenceValue = prompt;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); created++; }
            else { EditorUtility.SetDirty(asset); updated++; }
        }

        private static bool UpsertCase()
        {
            var path = Case03SeederCaseData.CaseAssetPath;
            var existing = AssetDatabase.LoadAssetAtPath<CaseData>(path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<CaseData>();
            Case03SeederCaseData.PopulateSerialized(new SerializedObject(asset));
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return true; }
            EditorUtility.SetDirty(asset);
            return false;
        }
    }
}
