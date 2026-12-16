using System.IO;
using G3MM4.Gameplay.Inference.Runtime.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G3MM4.Editor.Inference
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Scenes/Test/AndroidInferenceTest.unity</c>: a camera
    /// and an <see cref="InferenceSmokeTest"/>. Build Settings are left alone on
    /// purpose; the test guide explains how to build this scene alone.
    /// </summary>
    public static class AndroidInferenceTestSceneBuilder
    {
        internal const string ScenePath = "Assets/Gemma/Scenes/Test/AndroidInferenceTest.unity";

        [MenuItem("G3MM4/Test/Build Android Inference Test Scene")]
        public static void Build()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError("[AndroidInferenceTest] Hay escenas con cambios sin guardar. Guárdalas o descártalas y vuelve a intentar.");
                    return;
                }
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Escena de prueba",
                    $"{ScenePath} ya existe. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
            camera.orthographic = true;

            new GameObject("InferenceSmokeTest").AddComponent<InferenceSmokeTest>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }
    }
}
