using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Utilities
{
    [InitializeOnLoad]
    public class SceneDebug
    {
        static SceneDebug()
        {
            EditorApplication.delayCall += ListObjects;
        }

        private static void ListObjects()
        {
            Debug.Log("--- SCENE DEBUG: Root Objects ---");
            Scene scene = SceneManager.GetActiveScene();
            GameObject[] rootObjects = scene.GetRootGameObjects();
            foreach (GameObject go in rootObjects)
            {
                Debug.Log($"- {go.name} (Active: {go.activeInHierarchy})");
                PrintChildren(go, 1);
            }
            Debug.Log("--- SCENE DEBUG END ---");
        }

        private static void PrintChildren(GameObject parent, int indent)
        {
            string prefix = new string(' ', indent * 2);
            for (int i = 0; i < parent.transform.childCount; i++)
            {
                GameObject child = parent.transform.GetChild(i).gameObject;
                Debug.Log($"{prefix}L {child.name} (Active: {child.activeInHierarchy})");
                PrintChildren(child, indent + 1);
            }
        }
    }
}
