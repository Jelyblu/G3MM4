using G3MM4.Gameplay.Detective.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Detective
{
    /// <summary>
    /// Creates <c>DetectiveCommunicatorConfig.asset</c> with the default
    /// budget and three quick questions. Re-running keeps a config that was
    /// already edited by hand.
    /// </summary>
    public static class DetectiveCommunicatorSeeder
    {
        internal const string Folder = "Assets/Gemma/Data/Detective";
        internal const string ConfigPath = Folder + "/DetectiveCommunicatorConfig.asset";

        private static readonly (string Label, string Question, DetectiveQuestionKind Kind)[] QuickQuestions =
        {
            ("¿Qué hago ahora?", "Estoy atascado. ¿Qué debería revisar ahora?", DetectiveQuestionKind.NextStep),
            ("Vocabulario", "¿Qué significa la última palabra que descifré y cómo la uso en una frase?", DetectiveQuestionKind.Vocabulary),
            ("Gramática", "¿Cómo armo una pregunta en inglés para el interrogatorio?", DetectiveQuestionKind.Grammar),
        };

        [MenuItem("G3MM4/Data/Seed Detective Communicator")]
        public static void Seed() => LoadOrCreateConfig();

        /// <summary>Returns the config, creating it with defaults when missing.</summary>
        internal static DetectiveCommunicatorConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<DetectiveCommunicatorConfig>(ConfigPath);
            if (config != null) return config;

            EnsureFolder();
            config = ScriptableObject.CreateInstance<DetectiveCommunicatorConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);

            var so = new SerializedObject(config);
            so.FindProperty("_hintsPerCase").intValue = 3;
            var list = so.FindProperty("_quickQuestions");
            list.arraySize = QuickQuestions.Length;
            for (int i = 0; i < QuickQuestions.Length; i++)
            {
                var el = list.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("_label").stringValue = QuickQuestions[i].Label;
                el.FindPropertyRelative("_question").stringValue = QuickQuestions[i].Question;
                el.FindPropertyRelative("_kind").enumValueIndex = (int)QuickQuestions[i].Kind;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DetectiveCommunicatorSeeder] Created {ConfigPath}.");
            return config;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Gemma")) AssetDatabase.CreateFolder("Assets", "Gemma");
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Data")) AssetDatabase.CreateFolder("Assets/Gemma", "Data");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Gemma/Data", "Detective");
        }
    }
}
