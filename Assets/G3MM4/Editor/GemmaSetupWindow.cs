using UnityEngine;
using UnityEditor;
using System.IO;
using G3MM4.Gameplay.Chat.Runtime;

namespace G3MM4.Editor
{
    /// <summary>
    /// Editor window with quick-start instructions and validation
    /// for the Gemma on-device inference setup.
    /// </summary>
    public class GemmaSetupWindow : EditorWindow
    {
        private Vector2 _scroll;

        [MenuItem("Gemma/Setup Guide")]
        public static void ShowWindow()
        {
            GetWindow<GemmaSetupWindow>("Gemma Setup");
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Gemma On-Device Setup", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // ── Step 1: Model file ─────────────────────────────────
            DrawStep("1. Descargar el modelo cuantizado",
                "Descarga el modelo Gemma mas ligero en formato .task desde Kaggle:\n\n" +
                "  kaggle.com/models/google/gemma-3/tfLite/gemma3-1b-it-int4\n\n" +
                "Tamanio aproximado: ~500 MB (INT4 cuantizado).\n" +
                "Para Gemma 4, busca la variante 1B IT INT4 cuando este disponible.");

            string modelsDir = Path.Combine(Application.streamingAssetsPath, "Models");
            bool modelExists = Directory.Exists(modelsDir) &&
                               Directory.GetFiles(modelsDir, "*.task").Length > 0;

            DrawStatus("Modelo en StreamingAssets/Models/", modelExists);

            // ── Step 2: MediaPipe AAR ──────────────────────────────
            EditorGUILayout.Space();
            DrawStep("2. Agregar MediaPipe GenAI AAR (solo Android)",
                "Descarga el AAR de Maven Central:\n\n" +
                "  maven: com.google.mediapipe:tasks-genai:0.10.24\n\n" +
                "Copia el archivo .aar a:\n" +
                "  Assets/Plugins/Android/tasks-genai-*.aar\n\n" +
                "Tambien necesitas las dependencias:\n" +
                "  - tasks-genai-*.aar\n" +
                "  - mediapipe_tasks_genai_jni.so (incluido en el AAR)");

            string pluginsDir = Path.Combine(Application.dataPath, "Plugins", "Android");
            bool aarExists = Directory.Exists(pluginsDir) &&
                             Directory.GetFiles(pluginsDir, "*.aar").Length > 0;

            DrawStatus("AAR en Plugins/Android/", aarExists);

            // ── Step 3: Scene setup ────────────────────────────────
            EditorGUILayout.Space();
            DrawStep("3. Configurar la escena",
                "Agrega un GameObject vacio y ponle el componente:\n\n" +
                "  GemmaChatBootstrap\n\n" +
                "Esto crea automaticamente todo el stack (engine + UI) en runtime.\n" +
                "Para probar en el Editor se usa OllamaEngine con un modelo real local.");

            // ── Step 4: Build settings ─────────────────────────────
            EditorGUILayout.Space();
            DrawStep("4. Build Settings para Android",
                "- Target API Level: 26+ (Android 8.0)\n" +
                "- Scripting Backend: IL2CPP\n" +
                "- Target Architecture: ARM64\n" +
                "- Minimum API Level: 26\n" +
                "- Write Permission: External (para persistentDataPath)");

            // ── Quick actions ──────────────────────────────────────
            EditorGUILayout.Space(20);
            EditorGUILayout.LabelField("Acciones rapidas", EditorStyles.boldLabel);

            if (GUILayout.Button("Crear carpeta StreamingAssets/Models"))
            {
                Directory.CreateDirectory(modelsDir);
                AssetDatabase.Refresh();
            }

            if (GUILayout.Button("Agregar GemmaChatBootstrap a la escena"))
            {
                var go = new GameObject("GemmaChat");
                go.AddComponent<GemmaChatBootstrap>();
                Selection.activeGameObject = go;
                Undo.RegisterCreatedObjectUndo(go, "Create GemmaChat");
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawStep(string title, string description)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(description, MessageType.Info);
        }

        private void DrawStatus(string label, bool ok)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(ok ? "OK" : "FALTA", GUILayout.Width(50));
            EditorGUILayout.LabelField(label);
            EditorGUILayout.EndHorizontal();
        }
    }
}
