using System.Collections.Generic;
using G3MM4.Gameplay.Inference.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Utilities
{
    public static class InferenceDefaultsApplier
    {
        private const string DefaultModelFile = "Models/gemma3-1b-int4.task";
        private const string DefaultOllamaUrl = "http://localhost:11434";
        private const string DefaultOllamaModel = "gemma4:e2b";
        private const int DefaultTimeoutSeconds = 120;

        [MenuItem("Gemma/Inference/Apply Defaults To Project Assets")]
        public static void ApplyDefaultsToProjectAssets()
        {
            int updated = 0;
            updated += ApplyDefaultsToPrefabs();
            updated += ApplyDefaultsToScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[InferenceDefaultsApplier] Updated {updated} inference component(s).");
        }

        private static int ApplyDefaultsToPrefabs()
        {
            int updated = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Gemma/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                bool dirty = false;

                foreach (var engine in root.GetComponentsInChildren<InferenceEngineBase>(true))
                    dirty |= ApplyDefaults(engine);

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updated++;
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            return updated;
        }

        private static int ApplyDefaultsToScenes()
        {
            var originalScenePaths = CaptureOpenScenePaths();
            var originalActiveScenePath = SceneManager.GetActiveScene().path;
            int updated = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Gemma/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool dirty = false;

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var engine in root.GetComponentsInChildren<InferenceEngineBase>(true))
                        dirty |= ApplyDefaults(engine);
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    updated++;
                }
            }

            RestoreOpenScenes(originalScenePaths, originalActiveScenePath);
            return updated;
        }

        private static bool ApplyDefaults(InferenceEngineBase engine)
        {
            bool changed = false;
            var so = new SerializedObject(engine);

            changed |= SetString(so, "_modelFileName", DefaultModelFile);
            changed |= SetConfig(so.FindProperty("_config"));
            changed |= SetBool(so, "_loadOnStart", true);

            if (engine is OllamaEngine)
            {
                changed |= SetString(so, "_ollamaUrl", DefaultOllamaUrl);
                changed |= SetString(so, "_ollamaModel", DefaultOllamaModel);
                changed |= SetInt(so, "_timeoutSeconds", DefaultTimeoutSeconds);
            }

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(engine);
            }

            return changed;
        }

        private static bool SetConfig(SerializedProperty config)
        {
            bool changed = false;
            changed |= SetInt(config.FindPropertyRelative("MaxTokens"), 512);
            changed |= SetFloat(config.FindPropertyRelative("Temperature"), 0.8f);
            changed |= SetInt(config.FindPropertyRelative("TopK"), 40);
            changed |= SetInt(config.FindPropertyRelative("RandomSeed"), 0);
            changed |= SetInt(config.FindPropertyRelative("Backend"), (int)AccelerationBackend.Auto);
            return changed;
        }

        private static bool SetString(SerializedObject so, string propertyName, string value)
        {
            var property = so.FindProperty(propertyName);
            if (property == null || property.stringValue == value)
                return false;

            property.stringValue = value;
            return true;
        }

        private static bool SetInt(SerializedObject so, string propertyName, int value)
        {
            return SetInt(so.FindProperty(propertyName), value);
        }

        private static bool SetInt(SerializedProperty property, int value)
        {
            if (property == null || property.intValue == value)
                return false;

            property.intValue = value;
            return true;
        }

        private static bool SetFloat(SerializedProperty property, float value)
        {
            if (property == null || Mathf.Approximately(property.floatValue, value))
                return false;

            property.floatValue = value;
            return true;
        }

        private static bool SetBool(SerializedObject so, string propertyName, bool value)
        {
            var property = so.FindProperty(propertyName);
            if (property == null || property.boolValue == value)
                return false;

            property.boolValue = value;
            return true;
        }

        private static string[] CaptureOpenScenePaths()
        {
            var paths = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string path = SceneManager.GetSceneAt(i).path;
                if (!string.IsNullOrEmpty(path))
                    paths.Add(path);
            }
            return paths.ToArray();
        }

        private static void RestoreOpenScenes(string[] scenePaths, string activeScenePath)
        {
            if (scenePaths.Length == 0)
                return;

            for (int i = 0; i < scenePaths.Length; i++)
                EditorSceneManager.OpenScene(scenePaths[i], i == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);

            if (string.IsNullOrEmpty(activeScenePath))
                return;

            var activeScene = SceneManager.GetSceneByPath(activeScenePath);
            if (activeScene.IsValid())
                SceneManager.SetActiveScene(activeScene);
        }
    }
}
