using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Detective.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace G3MM4.Editor.Detective
{
    /// <summary>
    /// Adds the communicator prefab to the scene that is open, wired to
    /// that scene's <see cref="CaseController"/>. It only marks the scene
    /// dirty: saving stays a manual step, like the other builders.
    /// </summary>
    public static class DetectiveCommunicatorSceneInstaller
    {
        [MenuItem("G3MM4/UI/Add Detective Communicator to Open Scene")]
        public static void AddToOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogWarning("[DetectiveCommunicator] Open a case scene first.");
                return;
            }

            var existing = Object.FindFirstObjectByType<DetectiveCommunicatorUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Selection.activeObject = existing.gameObject;
                Debug.Log("[DetectiveCommunicator] The scene already has a communicator.");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DetectiveCommunicatorPrefabBuilder.PrefabPath);
            if (prefab == null) prefab = DetectiveCommunicatorPrefabBuilder.BuildAndSave();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var controller = Object.FindFirstObjectByType<CaseController>(FindObjectsInactive.Include);
            if (controller != null)
            {
                var so = new SerializedObject(instance.GetComponent<DetectiveCommunicatorUI>());
                so.FindProperty("_caseController").objectReferenceValue = controller;
                so.ApplyModifiedProperties();
            }

            EnsureEventSystem(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = instance;
        }

        private static void EnsureEventSystem(Scene scene)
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
    }
}
