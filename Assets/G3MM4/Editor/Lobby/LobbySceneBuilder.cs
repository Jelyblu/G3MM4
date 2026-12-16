using System.IO;
using G3MM4.Gameplay.Lobby.Data;
using G3MM4.Gameplay.Lobby.Runtime;
using G3MM4.Gameplay.Lobby.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Scenes/Lobby.unity</c> from scratch:
    /// Canvas + EventSystem + LobbyController wired to the registry
    /// asset, LobbyUI wired to the panels created by
    /// <see cref="LobbyUIBuilder"/>, and the CaseSelectionButton prefab
    /// baked by <see cref="LobbyCaseButtonPrefabBuilder"/>.
    ///
    /// Run once via the menu; re-running overwrites the scene file.
    /// AGENTS-unity-base.md forbids *courtesy* scene saves, but this
    /// scene is an explicit deliverable requested by the user — the same
    /// pattern used for Room 404.
    /// </summary>
    public static class LobbySceneBuilder
    {
        // build tag: v3 (shard loadout window)
        internal const string ScenesFolder = "Assets/Gemma/Scenes";
        internal const string ScenePath = ScenesFolder + "/Lobby.unity";

        [MenuItem("G3MM4/Scenes/Build Lobby Scene (safe)")]
        public static void BuildSafe()
        {
            if (File.Exists(ScenePath))
            {
                Debug.LogWarning($"[LobbySceneBuilder] {ScenePath} already exists — refusing to overwrite. Use 'REBUILD Lobby Scene (destructive)' to regenerate.");
                return;
            }
            Build();
        }

        [MenuItem("G3MM4/Scenes/REBUILD Lobby Scene (destructive)")]
        public static void BuildDestructive()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Rebuild Lobby scene?",
                    $"This will DELETE any manual Inspector edits made to {ScenePath} and regenerate from the builder.\n\nContinue?",
                    "Yes, overwrite", "Cancel"))
            {
                return;
            }
            Build();
        }

        public static void Build()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var s = EditorSceneManager.GetSceneAt(i);
                if (s.isDirty)
                {
                    Debug.LogError($"[LobbySceneBuilder] Scene '{s.name}' has unsaved changes — refusing to rebuild. Save or discard first, then retry.");
                    return;
                }
            }

            EnsureFolder();

            // Always (re)seed the registry so late-added cases (e.g. Case02
            // shipping after the registry was first created) appear in the
            // Lobby list without a manual step.
            LobbyRegistrySeeder.Seed();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LobbyCaseButtonPrefabBuilder.PrefabPath) == null)
                LobbyCaseButtonPrefabBuilder.BuildAndSave();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera(scene);
            BuildCanvas(scene, out var canvasRoot);
            BuildEventSystem(scene);
            var ui = BuildController(scene, canvasRoot);
            var loadout = LobbyLoadoutUIBuilder.BuildController(scene);
            LobbyLoadoutUIBuilder.BuildPanel(canvasRoot, loadout);
            var music = LobbyAmbienceBuilder.BuildMusic(scene);
            LobbyAmbienceBuilder.BuildMarius(canvasRoot, ui.MariusLine);
            // Last child, so the fade to black covers the modal too.
            var transition = LobbyAmbienceBuilder.BuildTransition(canvasRoot, music);
            var lobbyUi = new SerializedObject(canvasRoot.GetComponent<LobbyUI>());
            lobbyUi.FindProperty("_transition").objectReferenceValue = transition;
            lobbyUi.ApplyModifiedPropertiesWithoutUndo();

            LobbyStyle.ApplyBodyFonts(canvasRoot);
            canvasRoot.gameObject.AddComponent<CanvasGroup>();
            canvasRoot.gameObject.AddComponent<G3MM4.Gameplay.Shared.Runtime.UI.CanvasFadeIn>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[LobbySceneBuilder] Lobby scene written to {ScenePath}.");
        }

        /// <summary>
        /// The Lobby is all overlay UI, but without any camera the Game view
        /// shows "No cameras rendering" through the background's transparent edges.
        /// </summary>
        public static void BuildCamera(Scene scene)
        {
            var go = new GameObject("Main Camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.cullingMask = 0;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void BuildCanvas(Scene scene, out Transform canvasRoot)
        {
            var go = new GameObject("LobbyCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Scale by height: text keeps its size on any phone, and wider screens get more width.
            scaler.matchWidthOrHeight = 1f;

            canvasRoot = go.transform;
        }

        private static void BuildEventSystem(Scene scene)
        {
            // Same rule as the case scene builders: the project runs with the Input
            // System only, and StandaloneInputModule throws every frame there.
            var es = new GameObject("EventSystem", typeof(EventSystem),
#if ENABLE_INPUT_SYSTEM
                typeof(InputSystemUIInputModule));
#else
                typeof(StandaloneInputModule));
#endif
            SceneManager.MoveGameObjectToScene(es, scene);
        }

        private static LobbyUIBuilder.Result BuildController(Scene scene, Transform canvasRoot)
        {
            // LobbyController lives on its own persistent GO so cross-scene
            // state survives. LobbyUI lives on the Canvas subtree so its
            // serialized refs die and rebuild with the Lobby scene each time.
            var controllerGo = new GameObject("LobbyController", typeof(LobbyController));
            SceneManager.MoveGameObjectToScene(controllerGo, scene);

            var registry = AssetDatabase.LoadAssetAtPath<LobbyCaseRegistry>(LobbyRegistrySeeder.AssetPath);
            var controllerSO = new SerializedObject(controllerGo.GetComponent<LobbyController>());
            controllerSO.FindProperty("_registry").objectReferenceValue = registry;
            controllerSO.FindProperty("_saveSlot").intValue = 0;
            controllerSO.FindProperty("_persistAcrossScenes").boolValue = true;
            controllerSO.FindProperty("_caseSceneNameFormat").stringValue = "{0}Test";
            controllerSO.FindProperty("_caseScenePathFormat").stringValue = "Assets/Gemma/Scenes/Test/{0}.unity";
            controllerSO.ApplyModifiedPropertiesWithoutUndo();

            var buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LobbyCaseButtonPrefabBuilder.PrefabPath);
            var buttonComp = buttonPrefab != null ? buttonPrefab.GetComponent<CaseSelectionButton>() : null;

            var ui = LobbyUIBuilder.Build(canvasRoot);
            LobbyDifficultyUIBuilder.Build(canvasRoot);

            // Attach LobbyUI to the Canvas so it dies with the scene on unload.
            var uiComponent = canvasRoot.gameObject.AddComponent<LobbyUI>();
            var uiSO = new SerializedObject(uiComponent);
            uiSO.FindProperty("_caseListContainer").objectReferenceValue = ui.CaseListContainer;
            uiSO.FindProperty("_caseButtonPrefab").objectReferenceValue  = buttonComp;
            uiSO.FindProperty("_caseFile").objectReferenceValue          = ui.CaseFile;
            uiSO.FindProperty("_enterButton").objectReferenceValue       = ui.EnterButton;
            uiSO.FindProperty("_statsPanel").objectReferenceValue        = ui.StatsPanel;
            uiSO.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(ScenesFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma"))
                AssetDatabase.CreateFolder("Assets", "Gemma");
            var guid = AssetDatabase.CreateFolder("Assets/Gemma", "Scenes");
            if (string.IsNullOrEmpty(guid))
                throw new IOException($"CreateFolder failed for {ScenesFolder}");
        }
    }

    // Auto-trigger intentionally NOT provided for scene builders. Scene
    // rebuilds close the currently-open scene and can prompt the user to
    // save unsaved edits; running that on domain reload is unsafe
    // (races with AssetDatabase import, and can clobber user work). Use
    // the menu item G3MM4/Scenes/Build Lobby Scene from the Editor.
}
