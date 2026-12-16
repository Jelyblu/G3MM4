using System.IO;
using G3MM4.Gameplay.Reconstruction.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Reconstruction
{
    /// <summary>
    /// Creates or updates the <see cref="ReconstructionPuzzle"/> assets under
    /// <c>Assets/Gemma/Data/Reconstruction</c>. Idempotent: re-runs keep the
    /// asset GUIDs so cases and scenes that point at a puzzle stay wired.
    /// Content comes from GDD §5.3 (tutorial) and documentacion/Case02/design.md.
    /// </summary>
    public static class ReconstructionPuzzleSeeder
    {
        internal const string PuzzlesFolder = "Assets/Gemma/Data/Reconstruction";
        internal const string TutorialPath = PuzzlesFolder + "/Tutorial_BrokenWindow.asset";
        internal const string Case02Path = PuzzlesFolder + "/Case02_Extraction.asset";
        private const string Case02ShardsFolder = "Assets/Gemma/Data/RuneShards/Case02";

        private struct Def
        {
            public string Path, Id, Title, Instruction, Target, GrammarTag, SuccessText;
            public string[] Variants, Traps, ShardStems;
            public bool KeepFirstWordCase;
            public float TimeLimit;
            public int MaxAttempts;
        }

        [MenuItem("G3MM4/Data/Seed Reconstruction Puzzles")]
        public static void SeedAll()
        {
            EnsureFolder();
            Upsert(Tutorial());
            Upsert(Case02());
            AssetDatabase.SaveAssets();
            Debug.Log($"[ReconstructionPuzzleSeeder] Puzzles written to {PuzzlesFolder}.");
        }

        internal static ReconstructionPuzzle LoadCase02() =>
            AssetDatabase.LoadAssetAtPath<ReconstructionPuzzle>(Case02Path);

        internal static ReconstructionPuzzle LoadTutorial() =>
            AssetDatabase.LoadAssetAtPath<ReconstructionPuzzle>(TutorialPath);

        // ── Content ──────────────────────────────────────────────────

        // The GDD §5.3 example, kept forgiving: no attempt limit, one trap.
        private static Def Tutorial() => new Def
        {
            Path = TutorialPath,
            Id = "tutorial_broken_window",
            Title = "Simulación de prueba",
            Instruction = "Pistas capturadas: un sospechoso, una ventana rota. Ordena las palabras para que el holograma reproduzca lo que pasó.",
            Target = "The suspect broke the window.",
            Variants = new string[0],
            Traps = new[] { "broken" },
            KeepFirstWordCase = false,
            GrammarTag = "past_simple",
            TimeLimit = 60f,
            MaxAttempts = 0,
            SuccessText = "El holograma muestra al sospechoso rompiendo la ventana.",
            ShardStems = new string[0]
        };

        // Solace hides the agent behind the passive ("The module was removed.").
        // The player restores it in active voice; "was" and "by" are the traps
        // a passive-thinking player reaches for.
        private static Def Case02() => new Def
        {
            Path = Case02Path,
            Id = "case02_extraction",
            Title = "Reconstrucción: la extracción",
            Instruction = "La Dra. Solace solo dice \"The module was removed.\" Reconstruye quién lo hizo, en voz activa.",
            Target = "Solace removed Ori's Spanish module.",
            Variants = new string[0],
            Traps = new[] { "was", "by", "removes" },
            KeepFirstWordCase = true,
            GrammarTag = "active_voice",
            TimeLimit = 75f,
            MaxAttempts = 3,
            SuccessText = "El holograma muestra a Solace con el módulo de Ori-8 en la mano.",
            ShardStems = new[] { "case02_scalpel", "case02_undergo" }
        };

        // ── Upsert ───────────────────────────────────────────────────

        private static void Upsert(Def d)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ReconstructionPuzzle>(d.Path);
            var asset = existing != null ? existing : ScriptableObject.CreateInstance<ReconstructionPuzzle>();
            var so = new SerializedObject(asset);
            so.FindProperty("_puzzleId").stringValue = d.Id;
            so.FindProperty("_title").stringValue = d.Title;
            so.FindProperty("_instruction").stringValue = d.Instruction;
            so.FindProperty("_targetSentence").stringValue = d.Target;
            SetStrings(so.FindProperty("_acceptedVariants"), d.Variants);
            SetStrings(so.FindProperty("_trapWords"), d.Traps);
            so.FindProperty("_keepFirstWordCase").boolValue = d.KeepFirstWordCase;
            so.FindProperty("_grammarTag").stringValue = d.GrammarTag;
            so.FindProperty("_timeLimitSeconds").floatValue = d.TimeLimit;
            so.FindProperty("_maxAttempts").intValue = d.MaxAttempts;
            so.FindProperty("_successText").stringValue = d.SuccessText;
            SetShards(so.FindProperty("_relatedShards"), d.ShardStems);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (existing == null) AssetDatabase.CreateAsset(asset, d.Path);
            else EditorUtility.SetDirty(asset);
        }

        private static void SetStrings(SerializedProperty prop, string[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        // Missing shards (Case02 not seeded yet) are skipped, not left as null slots.
        private static void SetShards(SerializedProperty prop, string[] stems)
        {
            prop.arraySize = 0;
            foreach (var stem in stems)
            {
                var shard = AssetDatabase.LoadAssetAtPath<RuneShard>($"{Case02ShardsFolder}/{stem}.asset");
                if (shard == null) continue;
                prop.arraySize++;
                prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = shard;
            }
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(PuzzlesFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Data"))
                throw new IOException("Assets/Gemma/Data is missing. Open the project root that ships it.");
            AssetDatabase.CreateFolder("Assets/Gemma/Data", "Reconstruction");
        }
    }
}
