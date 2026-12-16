using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Translation.Runtime.UI;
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

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Editor tool orchestrator: wires the Room 404 scene (via
    /// <see cref="Room404SceneBuilder"/>) plus the Case01 scene's entrance
    /// button that leads to it, and registers both scenes in Build Settings.
    /// </summary>
    public static class Room404FlowSetup
    {
        private const string CaseScenePath = "Assets/Gemma/Scenes/Test/Case01Test.unity";
        private const string RoomScenePath = "Assets/Gemma/Scenes/Test/Case01Room404.unity";
        private const string RoomSceneName = "Case01Room404";
        private const string CaseSceneName = "Case01Test";
        private const string EidolonProfilePath = "Assets/Gemma/Data/NPCs/Eidolon-404.asset";
        private const string InferenceEnginePrefabPath = "Assets/Gemma/Prefabs/System/InferenceEngine.prefab";
        private const string TranslationUiPrefabPath = "Assets/Gemma/Prefabs/UI/TranslationUI.prefab";

        [MenuItem("Gemma/Setup/Room 404 Flow")]
        public static void Run()
        {
            SetupRoomScene();
            SetupCaseSceneEntrance();
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Room404FlowSetup] Room 404 flow configured.");
        }

        // ── Room scene ───────────────────────────────────────────────────

        private static void SetupRoomScene()
        {
            Scene scene = EditorSceneManager.OpenScene(RoomScenePath, OpenSceneMode.Single);
            DestroySceneObject("Room404_Runtime");
            DestroySceneObject("Room404_Canvas");
            DestroySceneObject("Room404_EventSystem");
            DestroySceneObject("EidolonInterrogation");
            DestroySceneObject("TranslationUI");
            DestroySceneObject("Vesper");

            ConfigureMainCamera();
            Room404VesperVisuals.CreateScenePresence();

            var runtime = new GameObject("Room404_Runtime");
            var controller = runtime.AddComponent<Room404SceneController>();

            var eidolonProfile = AssetDatabase.LoadAssetAtPath<NPCProfile>(EidolonProfilePath);
            var eidolonUi = InstantiateEidolonInterrogation(eidolonProfile);
            InstantiateTranslationUi();

            Canvas canvas = CreateCanvas("Room404_Canvas", 10);
            CreateEventSystem("Room404_EventSystem");

            Room404SceneBuilder.BuildAndWire(
                scene, controller, eidolonProfile, eidolonUi, canvas,
                CaseSceneName, CaseScenePath);
        }

        private static void ConfigureMainCamera()
        {
            Camera camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camera = go.GetComponent<Camera>();
            }
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.018f, 0.024f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.transform.rotation = Quaternion.identity;
        }

        // ── Case scene entrance ─────────────────────────────────────────

        private static void SetupCaseSceneEntrance()
        {
            Scene scene = EditorSceneManager.OpenScene(CaseScenePath, OpenSceneMode.Single);
            DestroySceneObject("Room404EntranceCanvas");

            CaseController caseController = Object.FindFirstObjectByType<CaseController>(FindObjectsInactive.Include);
            if (caseController != null)
                SerializedFields.SetBool(caseController, "_persistAcrossScenes", true);

            Canvas canvas = CreateCanvas("Room404EntranceCanvas", 80);
            var gate = canvas.gameObject.AddComponent<Room404EntranceButton>();

            Button enterButton = CreateButton(
                canvas.GetComponent<RectTransform>(), "EnterRoom404Button",
                Anchored(1f, 0f, 1f, 0f, -184f, 64f, 288f, 48f),
                "Enter Room 404", new Color(0.9f, 0.63f, 0.18f, 1f));

            var label = enterButton.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            SerializedFields.SetObject(gate, "_caseController", caseController);
            SerializedFields.SetObject(gate, "_button", enterButton);
            SerializedFields.SetObject(gate, "_buttonRoot", enterButton.gameObject);
            SerializedFields.SetObject(gate, "_label", label);
            SerializedFields.SetString(gate, "_targetSceneName", RoomSceneName);
            SerializedFields.SetString(gate, "_targetScenePath", RoomScenePath);
            SerializedFields.SetString(gate, "_buttonText", "Enter Room 404");
            SerializedFields.SetString(gate, "_requiredNpcId", "aegis_7");
            SerializedFields.SetBool(gate, "_requireInterrogationExit", true);
            SerializedFields.SetBool(gate, "_hideUntilAvailable", true);

            enterButton.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ── Helpers ─────────────────────────────────────────────────────

        private static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static InterrogationGameUI InstantiateEidolonInterrogation(NPCProfile eidolonProfile)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InferenceEnginePrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Room404FlowSetup] Missing prefab: {InferenceEnginePrefabPath}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return null;

            instance.name = "EidolonInterrogation";
            var ui = instance.GetComponent<InterrogationGameUI>();
            if (ui != null)
            {
                SerializedFields.SetObject(ui, "_npcProfile", eidolonProfile);
                SerializedFields.SetBool(ui, "_allowExitAfterFirstResponse", true);
                var uiRoot = SerializedFields.GetObject<GameObject>(ui, "_uiRoot");
                if (uiRoot != null) uiRoot.SetActive(false);
            }
            var binder = instance.GetComponent<CaseInterrogationBinder>();
            if (binder != null)
                SerializedFields.SetBool(binder, "_advanceObjectiveOnSuccess", false);
            return ui;
        }

        private static TranslationGameUI InstantiateTranslationUi()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TranslationUiPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Room404FlowSetup] Missing prefab: {TranslationUiPrefabPath}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return null;

            instance.name = "TranslationUI";
            var canvas = instance.GetComponentInChildren<Canvas>(true);
            if (canvas != null) canvas.sortingOrder = 60;
            var ui = instance.GetComponent<TranslationGameUI>();
            if (ui != null) SerializedFields.SetBool(ui, "_hideCanvasOnAwake", true);
            return ui;
        }

        private static void CreateEventSystem(string name)
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject(name, typeof(EventSystem),
#if ENABLE_INPUT_SYSTEM
                typeof(InputSystemUIInputModule));
#else
                typeof(StandaloneInputModule));
#endif
            go.name = name;
        }

        private static void DestroySceneObject(string name)
        {
            var transforms = Resources.FindObjectsOfTypeAll<Transform>();
            var activeScene = SceneManager.GetActiveScene();
            for (int i = transforms.Length - 1; i >= 0; i--)
            {
                var t = transforms[i];
                if (t == null || t.gameObject.scene != activeScene || t.name != name) continue;
                Object.DestroyImmediate(t.gameObject);
            }
        }

        private static void EnsureBuildSettings()
        {
            string[] required = { CaseScenePath, RoomScenePath };
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < required.Length; i++)
            {
                int idx = scenes.FindIndex(s => s.path == required[i]);
                if (idx >= 0) { scenes[idx].enabled = true; continue; }
                scenes.Add(new EditorBuildSettingsScene(required[i], true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
