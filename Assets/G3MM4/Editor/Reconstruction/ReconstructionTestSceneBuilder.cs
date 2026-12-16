using System.IO;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Reconstruction.Data;
using G3MM4.Gameplay.Reconstruction.Runtime.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace G3MM4.Editor.Reconstruction
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Scenes/Test/ReconstructionTest.unity</c>: the
    /// simulation panel opened on the tutorial puzzle, plus a launcher with one
    /// button per seeded puzzle. It overwrites the scene file, so the default
    /// menu refuses when the scene exists and the destructive one asks first.
    /// </summary>
    public static class ReconstructionTestSceneBuilder
    {
        internal const string ScenesFolder = "Assets/Gemma/Scenes/Test";
        internal const string ScenePath = ScenesFolder + "/ReconstructionTest.unity";

        [MenuItem("G3MM4/Scenes/Build ReconstructionTest (safe)")]
        public static void BuildSafe()
        {
            if (File.Exists(ScenePath))
            {
                Debug.LogWarning($"[ReconstructionTestSceneBuilder] {ScenePath} already exists — refusing to overwrite. Use 'REBUILD ReconstructionTest (destructive)' to regenerate.");
                return;
            }
            BuildInternal();
        }

        [MenuItem("G3MM4/Scenes/REBUILD ReconstructionTest (destructive)")]
        public static void BuildDestructive()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Rebuild ReconstructionTest?",
                    $"This will DELETE any manual Inspector edits made to {ScenePath}.\n\nContinue?",
                    "Yes, overwrite", "Cancel"))
                return;
            BuildInternal();
        }

        private static void BuildInternal()
        {
            // NewScene(Single) would otherwise prompt to save and can clobber user work.
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var open = EditorSceneManager.GetSceneAt(i);
                if (open.isDirty)
                {
                    Debug.LogError($"[ReconstructionTestSceneBuilder] Scene '{open.name}' has unsaved changes — refusing to rebuild. Save or discard first, then re-invoke this menu.");
                    return;
                }
            }

            if (ReconstructionPuzzleSeeder.LoadTutorial() == null || ReconstructionPuzzleSeeder.LoadCase02() == null)
                ReconstructionPuzzleSeeder.SeedAll();
            var tutorial = ReconstructionPuzzleSeeder.LoadTutorial();
            var case02 = ReconstructionPuzzleSeeder.LoadCase02();

            // New scene first: the prefab builder creates temp objects in the active scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReconstructionUIPrefabBuilder.PrefabPath);
            if (prefab == null) prefab = ReconstructionUIPrefabBuilder.BuildAndSave();
            if (prefab == null) return;

            BuildCamera(scene);
            BuildEventSystem(scene);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var ui = instance.GetComponent<ReconstructionGameUI>();
            SerializedFields.SetObject(ui, "_puzzle", tutorial);
            SerializedFields.SetBool(ui, "_openOnStart", true);

            BuildLauncher(scene, ui, tutorial, case02);

            EnsureFolder();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[ReconstructionTestSceneBuilder] Scene written to {ScenePath}. Press Play: the tutorial puzzle opens by itself.");
        }

        private static void BuildCamera(Scene scene)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.tag = "MainCamera";
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.012f, 0.018f, 1f);
            camera.orthographic = true;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void BuildEventSystem(Scene scene)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        // Lets the tester reopen the panel after closing it, or switch puzzle.
        private static void BuildLauncher(Scene scene, ReconstructionGameUI ui,
            ReconstructionPuzzle tutorial, ReconstructionPuzzle case02)
        {
            var go = new GameObject("Launcher_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            AddLaunchButton(go.transform, "OpenTutorial", "Abrir: simulación de prueba", 0f, ui, tutorial);
            AddLaunchButton(go.transform, "OpenCase02", "Abrir: caso 02, la extracción", -80f, ui, case02);
        }

        private static void AddLaunchButton(Transform parent, string name, string label, float y,
            ReconstructionGameUI ui, ReconstructionPuzzle puzzle)
        {
            if (puzzle == null) return;
            var btnGo = EditorUIFactory.CreateButton(name, parent, label, new Color(0.12f, 0.28f, 0.42f, 1f));
            EditorUIFactory.SetAnchored(btnGo.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f,
                new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(420f, 64f));
            UnityEventTools.AddObjectPersistentListener(btnGo.GetComponent<Button>().onClick, ui.Open, puzzle);
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(ScenesFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Scenes"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Scenes");
            AssetDatabase.CreateFolder("Assets/Gemma/Scenes", "Test");
        }
    }
}
