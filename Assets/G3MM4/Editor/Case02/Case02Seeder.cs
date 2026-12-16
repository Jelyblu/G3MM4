using System.IO;
using G3MM4.Editor.Reconstruction;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Prompts.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// Auto-triggers <see cref="Case02Seeder.SeedAll"/> on domain reload
    /// when a marker file exists at Library/g3mm4_seed_case02.trigger.
    /// Used by CI runs that have no open Editor to run the menu in.
    /// The marker is deleted after the first successful run.
    /// </summary>
    /// <summary>Fires when Unity recompiles Editor scripts.</summary>
    internal static class Case02SeederAutoTrigger
    {
        private const string MarkerPath = "Library/g3mm4_seed_case02.trigger";

        [UnityEditor.Callbacks.DidReloadScripts]
        [InitializeOnLoadMethod]
        private static void CheckAndSeed()
        {
            var abs = Path.GetFullPath(MarkerPath);
            if (!File.Exists(abs)) return;
            Debug.Log($"[Case02SeederAutoTrigger] running SeedAll (marker at {abs})");
            try
            {
                Case02Seeder.SeedAll();
                Debug.Log("[Case02SeederAutoTrigger] SeedAll completed OK");
                // Only delete on success — a broken seed should re-run on the
                // next domain reload instead of silently swallowing itself.
                try { File.Delete(abs); } catch { }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Case02SeederAutoTrigger] SeedAll threw; marker preserved for retry: {e}");
            }
        }
    }


    /// <summary>
    /// One-click Editor pipeline that materializes every ScriptableObject
    /// required by Case02 "Ecos en la Carne" from the pinned design in
    /// <c>documentacion/Case02/design.md</c>. Idempotent — re-runs upsert
    /// existing assets so designers can iterate on wording without losing
    /// GUIDs (and therefore without breaking scene references).
    ///
    /// Directory layout:
    ///   Assets/Gemma/Data/RuneShards/Case02/*.asset
    ///   Assets/Gemma/Data/NPCs/Case02/*.asset
    ///   Assets/Gemma/Data/Prompts/Interrogation/Case02/*.asset
    ///   Assets/Gemma/Data/Reconstruction/Case02_Extraction.asset
    ///   Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset
    /// </summary>
    public static class Case02Seeder
    {
        // build tag: v1
        internal const string RunesFolder   = "Assets/Gemma/Data/RuneShards/Case02";
        internal const string NpcsFolder    = "Assets/Gemma/Data/NPCs/Case02";
        internal const string PromptsFolder = "Assets/Gemma/Data/Prompts/Interrogation/Case02";
        internal const string CasesFolder   = "Assets/Gemma/Data/Cases";

        [MenuItem("G3MM4/Data/Seed Case02 (full)")]
        public static void SeedAll()
        {
            EnsureFolders();

            int shardsCreated = 0, shardsUpdated = 0;
            var shards = Case02SeederShardData.All();
            foreach (var s in shards)
                UpsertShard(s, ref shardsCreated, ref shardsUpdated);
            AssetDatabase.SaveAssets(); // flush so shard GUIDs resolve in later refs

            int promptsCreated = 0, promptsUpdated = 0;
            var prompts = Case02SeederNpcData.PromptDefs();
            foreach (var p in prompts)
                UpsertPrompt(p, ref promptsCreated, ref promptsUpdated);
            AssetDatabase.SaveAssets(); // flush prompts before npcs reference them

            int npcsCreated = 0, npcsUpdated = 0;
            var npcs = Case02SeederNpcData.NpcDefs();
            foreach (var n in npcs)
                UpsertNpc(n, ref npcsCreated, ref npcsUpdated);
            AssetDatabase.SaveAssets(); // flush npcs before case references them

            // The case's ReconstructScene objective points at this puzzle asset.
            ReconstructionPuzzleSeeder.SeedAll();

            bool caseCreated = UpsertCase();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Case02Seeder] shards +{shardsCreated}/~{shardsUpdated}, " +
                $"prompts +{promptsCreated}/~{promptsUpdated}, " +
                $"npcs +{npcsCreated}/~{npcsUpdated}, " +
                $"case {(caseCreated ? "created" : "updated")}. See documentacion/Case02/design.md."
            );
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Gemma/Data/RuneShards", "Case02");
            EnsureFolder("Assets/Gemma/Data/NPCs", "Case02");
            EnsureFolder("Assets/Gemma/Data/Prompts", "Interrogation");
            EnsureFolder("Assets/Gemma/Data/Prompts/Interrogation", "Case02");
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

        private static void UpsertShard(Case02SeederShardData.Def d, ref int created, ref int updated)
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
            so.FindProperty("_grammarTag").stringValue    = d.GrammarTag;
            so.FindProperty("_topicTag").stringValue      = d.Topic;
            so.FindProperty("_factionTag").stringValue    = d.Faction;
            so.FindProperty("_description").stringValue   = d.Description;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); created++; }
            else { EditorUtility.SetDirty(asset); updated++; }
        }

        private static void UpsertPrompt(Case02SeederNpcData.PromptDef d, ref int created, ref int updated)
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

        private static void UpsertNpc(Case02SeederNpcData.NpcDef d, ref int created, ref int updated)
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
            var path = $"{CasesFolder}/Case02_EcosEnLaCarne.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CaseData>(path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<CaseData>();
            Case02SeederCaseData.PopulateSerialized(new SerializedObject(asset));
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return true; }
            EditorUtility.SetDirty(asset);
            return false;
        }
    }
}
