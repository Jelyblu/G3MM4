using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Prompts.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Editor menu that seeds example <see cref="PromptAsset"/> files under
    /// <c>Assets/Gemma/Data/Prompts/</c> for the Case01 NPCs. Idempotent —
    /// existing assets are skipped, not overwritten. Runs once by hand.
    /// </summary>
    public static class PromptAssetSeeder
    {
        private const string BasePath = "Assets/Gemma/Data/Prompts";

        [MenuItem("Gemma/Data/Seed Case01 Prompt Assets")]
        public static void SeedCase01Prompts()
        {
            int created = 0, skipped = 0;

            Seed($"{BasePath}/Interrogation/npc_kaito_default.asset",
                promptId: "interrogation.kaito",
                purpose: "System prompt de Kaito, informante hostil en un bar cyberpunk. Se activa cuando InterrogationGameUI apunta al NPCProfile de Kaito.",
                template:
                    "You are {NPC}, a hostile cyberpunk informant in a neon-lit bar. " +
                    "You distrust corporate agents. The player is trying to extract " +
                    "information about Server Zeta. Always respond in English, in character. " +
                    "Score tension_level negatively when the player is rude OR when their " +
                    "English grammar is clearly wrong; positively when they are respectful " +
                    "and grammatically correct. " +
                    "If the player's English has a clear grammar mistake, give a very short " +
                    "correction in grammar_feedback (in English, one sentence). " +
                    "If grammar is fine, leave grammar_feedback as an empty string.",
                dto: "InterrogationResponse",
                ref created, ref skipped);

            Seed($"{BasePath}/Interrogation/npc_aegis_default.asset",
                promptId: "interrogation.aegis_7",
                purpose: "System prompt de Aegis-7, guardia mecánico del hotel. Protocolar, formal, difícil de convencer sin lenguaje adecuado.",
                template:
                    "You are {NPC}, a mechanized hotel guard bound to protocol. You do not open " +
                    "access without proper vocabulary and formal English. Respond in English, " +
                    "in character, short and precise. " +
                    "Score tension_level negatively when the player is rude, sloppy, or bypasses " +
                    "hotel protocol; positively when they use formal English and correct hotel " +
                    "service vocabulary. " +
                    "Grammar feedback: give one concise correction if the player's English is " +
                    "broken; empty otherwise.",
                dto: "InterrogationResponse",
                ref created, ref skipped);

            Seed($"{BasePath}/Interrogation/npc_eidolon_default.asset",
                promptId: "interrogation.eidolon_404",
                purpose: "System prompt de Eidolon-404, companion AI ilegal en Room 404. Íntimo, asustado, protector de Vesper. Las directivas de turno vienen de EidolonNarrativeDirectives.",
                template:
                    "You are {NPC}, an illegal companion AI hidden in Room 404, linked to Vesper. " +
                    "You are intimate, vulnerable, and terrified of the Order deleting you or " +
                    "exposing Vesper. Respond in English, in character. Never say the player is " +
                    "Vesper. " +
                    "Keep tension_level at 0 or positive for gentle wording; drop it only for " +
                    "threat/audit/deletion language. " +
                    "Grammar feedback: only for concrete corrections to the player's English, " +
                    "empty otherwise.",
                dto: "InterrogationResponse",
                ref created, ref skipped);

            Seed($"{BasePath}/Cases/marius_detective_default.asset",
                promptId: "cases.marius_narrator",
                purpose: "Narrador detective — comentario de Marius al escanear cualquier objeto. Placeholders: {DisplayName}, {Classification}, {ShardLine}, {NewShard}, {ScanInformation}. Se asigna en CaseInterestObject2D._detectivePromptOverride.",
                template:
                    "[CaseInterestInspection]\n" +
                    "Act as Marius, G3MM4's detective mentor. Respond in English, with a cyberpunk noir voice, maximum 2 sentences. " +
                    "Stay in character and do not mention that you are a model.\n\n" +
                    "Inspected object: {DisplayName}\n" +
                    "Classification: {Classification}\n" +
                    "{ShardLine}\n" +
                    "New shard in inventory: {NewShard}\n" +
                    "Scan information: {ScanInformation}",
                dto: "",
                ref created, ref skipped);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[PromptAssetSeeder] {created} created, {skipped} skipped (already existed).");
        }

        /// <summary>
        /// Wires each seeded PromptAsset to its matching NPCProfile by
        /// setting the `_systemPromptAsset` slot. Idempotent — writes only
        /// if the slot is currently null. Run this after
        /// <see cref="SeedCase01Prompts"/>.
        /// </summary>
        [MenuItem("Gemma/Data/Wire PromptAssets to Case01 NPCs")]
        public static void WirePromptAssetsToCase01Npcs()
        {
            int wired = 0, skipped = 0, missing = 0;

            AssignIfMissing("Assets/Gemma/Data/NPCs/Aegis-7.asset",
                $"{BasePath}/Interrogation/npc_aegis_default.asset",
                ref wired, ref skipped, ref missing);

            AssignIfMissing("Assets/Gemma/Data/NPCs/Eidolon-404.asset",
                $"{BasePath}/Interrogation/npc_eidolon_default.asset",
                ref wired, ref skipped, ref missing);

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"[PromptAssetSeeder] Wired {wired}, skipped {skipped} " +
                $"(already had asset), {missing} missing (profile or prompt not found).");
        }

        private static void AssignIfMissing(
            string npcAssetPath, string promptAssetPath,
            ref int wired, ref int skipped, ref int missing)
        {
            var profile = AssetDatabase.LoadAssetAtPath<NPCProfile>(npcAssetPath);
            var prompt = AssetDatabase.LoadAssetAtPath<PromptAsset>(promptAssetPath);
            if (profile == null || prompt == null) { missing++; return; }

            var so = new SerializedObject(profile);
            var prop = so.FindProperty("_systemPromptAsset");
            if (prop == null) { missing++; return; }
            if (prop.objectReferenceValue != null) { skipped++; return; }

            prop.objectReferenceValue = prompt;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            wired++;
        }

        private static void Seed(
            string path, string promptId, string purpose, string template, string dto,
            ref int created, ref int skipped)
        {
            if (AssetDatabase.LoadAssetAtPath<PromptAsset>(path) != null) { skipped++; return; }

            var asset = ScriptableObject.CreateInstance<PromptAsset>();
            var so = new SerializedObject(asset);
            so.FindProperty("_promptId").stringValue = promptId;
            so.FindProperty("_purpose").stringValue = purpose;
            so.FindProperty("_template").stringValue = template;
            so.FindProperty("_dtoName").stringValue = dto;
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(asset, path);
            created++;
        }
    }
}
