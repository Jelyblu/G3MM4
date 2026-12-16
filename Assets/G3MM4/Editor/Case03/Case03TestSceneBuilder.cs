using System.IO;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Lobby.Runtime;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Translation.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static G3MM4.Editor.Utilities.Room404UIFactory;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Scenes/Test/Case03Test.unity</c> — the
    /// playable scene for Case03 "El Robo en el Distrito de Vapor". Reproduces Case01's
    /// mechanics (scan shards + interrogate NPCs + decide ending) using
    /// the same building blocks: <see cref="CaseController"/>,
    /// <see cref="CaseInterestObject2D"/>,
    /// <see cref="CaseGuardInterrogationTarget2D"/>,
    /// <see cref="CaseInterestInspectionUI"/>, and the shared
    /// <c>InferenceEngine.prefab</c> for the LLM-driven interrogations.
    ///
    /// <para><b>Safety:</b> this builder OVERWRITES the scene file. It is
    /// scaffold-once, not idempotent for hand-tuned scenes. The default
    /// menu (<c>Build (safe)</c>) refuses if the scene already exists.
    /// Use <c>REBUILD (destructive)</c> only when you accept losing
    /// manual Inspector edits made to the scene.</para>
    /// </summary>
    public static class Case03TestSceneBuilder
    {
        internal const string ScenesFolder = "Assets/Gemma/Scenes/Test";
        internal const string ScenePath = ScenesFolder + "/Case03Test.unity";
        internal const string SceneName = "Case03Test";
        private const string CaseDataPath = Case03SeederCaseData.CaseAssetPath;
        private const string InferenceEnginePrefabPath = "Assets/Gemma/Prefabs/System/InferenceEngine.prefab";
        private const string TranslationUiPrefabPath = "Assets/Gemma/Prefabs/UI/TranslationUI.prefab";

        [MenuItem("G3MM4/Scenes/Build Case03Test (safe)")]
        public static void BuildSafe()
        {
            if (File.Exists(ScenePath))
            {
                Debug.LogWarning($"[Case03TestSceneBuilder] {ScenePath} already exists — refusing to overwrite. Use 'REBUILD Case03Test (destructive)' to regenerate.");
                return;
            }
            BuildInternal();
        }

        [MenuItem("G3MM4/Scenes/REBUILD Case03Test (destructive)")]
        public static void BuildDestructive()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Rebuild Case03Test?",
                    $"This will DELETE any manual Inspector edits made to {ScenePath} and regenerate the scene from the builder.\n\nContinue?",
                    "Yes, overwrite", "Cancel"))
            {
                return;
            }
            BuildInternal();
        }

        private static void BuildInternal()
        {
            // Guard: refuse if ANY scene in the editor has unsaved changes.
            // NewScene(Single) would otherwise pop a "Save scene?" dialog
            // that blocks non-interactive automation and can clobber
            // user work.
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var s = EditorSceneManager.GetSceneAt(i);
                if (s.isDirty)
                {
                    Debug.LogError($"[Case03TestSceneBuilder] Scene '{s.name}' has unsaved changes — refusing to rebuild. Save or discard first (File > Save / Ctrl+S), then re-invoke this menu.");
                    return;
                }
            }

            EnsureFolder();
            var caseData = AssetDatabase.LoadAssetAtPath<CaseData>(CaseDataPath);
            if (caseData == null)
            {
                Debug.LogError("[Case03TestSceneBuilder] Case03_RoboDistritoVapor.asset not found. Run G3MM4/Data/Seed Case03 (full) first.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureCamera(scene);
            BuildEventSystem(scene);

            var systems = Case03TestSceneSystems.Instantiate(scene, caseData);
            var canvas = BuildOverlayCanvas(scene);
            Case03TestSceneUI.Build(canvas.transform, caseData, systems);
            Case03TestSceneWorld.Build(scene, caseData, systems);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EnsureInBuildSettings(ScenePath);
            Debug.Log($"[Case03TestSceneBuilder] Case03 scene written to {ScenePath} and listed in the build scene list.");
        }

        /// <summary>The Lobby loads cases by scene name, which only works
        /// for scenes in the build list, so the builder adds its own.</summary>
        private static void EnsureInBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == path) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
            {
                new EditorBuildSettingsScene(path, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ── Scene infra ──────────────────────────────────────────────

        private static void ConfigureCamera(Scene scene)
        {
            Camera camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(go, scene);
                camera = go.GetComponent<Camera>();
            }
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.020f, 0.012f, 0.006f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.transform.rotation = Quaternion.identity;
        }

        private static void BuildEventSystem(Scene scene)
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem),
#if ENABLE_INPUT_SYSTEM
                typeof(InputSystemUIInputModule));
#else
                typeof(StandaloneInputModule));
#endif
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        private static Canvas BuildOverlayCanvas(Scene scene)
        {
            var go = new GameObject("Case03_Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(ScenesFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma"))
                AssetDatabase.CreateFolder("Assets", "Gemma");
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Scenes"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Scenes");
            var guid = AssetDatabase.CreateFolder("Assets/Gemma/Scenes", "Test");
            if (string.IsNullOrEmpty(guid))
                throw new IOException($"CreateFolder failed for {ScenesFolder}");
        }

        // ── Automation hook ─────────────────────────────────────────

        internal static void BuildViaAutomation()
        {
            if (File.Exists(ScenePath)) File.Delete(ScenePath);
            var meta = ScenePath + ".meta";
            if (File.Exists(meta)) File.Delete(meta);
            AssetDatabase.Refresh();
            BuildInternal();
        }

        // ── Prefab helpers (shared with Case03TestSceneSystems) ─────

        internal static InterrogationGameUI InstantiateInterrogation(NPCProfile firstNpc)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InferenceEnginePrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Case03TestSceneBuilder] Missing prefab: {InferenceEnginePrefabPath}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return null;
            instance.name = "Case03Interrogation";
            var ui = instance.GetComponent<InterrogationGameUI>();
            if (ui != null)
            {
                SerializedFields.SetObject(ui, "_npcProfile", firstNpc);
                SerializedFields.SetBool(ui, "_allowExitAfterFirstResponse", true);
                var uiRoot = SerializedFields.GetObject<GameObject>(ui, "_uiRoot");
                if (uiRoot != null) uiRoot.SetActive(false);
            }
            return ui;
        }

        internal static TranslationGameUI InstantiateTranslationUi()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TranslationUiPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Case03TestSceneBuilder] Missing prefab: {TranslationUiPrefabPath}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return null;
            instance.name = "Case03_TranslationUI";
            var canvas = instance.GetComponentInChildren<Canvas>(true);
            if (canvas != null) canvas.sortingOrder = 60;
            var ui = instance.GetComponent<TranslationGameUI>();
            if (ui != null) SerializedFields.SetBool(ui, "_hideCanvasOnAwake", true);
            return ui;
        }
    }

    // Auto-trigger intentionally NOT provided for this scene builder.
    // Scene builds close the currently-open scene and can prompt the user
    // to save unsaved edits; running that on domain reload is unsafe
    // (races with AssetDatabase import, and can clobber user work). Use
    // the menu items above from the Unity Editor when you need to rebuild.
}
