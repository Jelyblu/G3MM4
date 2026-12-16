using UnityEngine;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Chat.Runtime
{
    /// <summary>
    /// Drop this on any GameObject in the scene to auto-create the full
    /// Gemma chat stack at runtime. No prefab wiring needed.
    /// </summary>
    public class GemmaChatBootstrap : MonoBehaviour
    {
        [Header("Model")]
        [Tooltip("Model file inside StreamingAssets/ (e.g. Models/gemma3-1b-int4.task)")]
        [SerializeField] private string _modelFile = "Models/gemma3-1b-int4.task";

        [Header("Inference")]
        [SerializeField] private InferenceConfig _config = InferenceConfig.Default;

        [Header("Editor Engine")]
        [Tooltip("Base URL of the local Ollama server.")]
        [SerializeField] private string _ollamaUrl = "http://localhost:11434";

        [Tooltip("Ollama model tag (as shown by `ollama list`).")]
        [SerializeField] private string _ollamaModel = "gemma4:e2b";

        private void Start()
        {
            // Create the engine GameObject.
            var go = new GameObject("GemmaEngine");
            go.transform.SetParent(transform);

            // GemmaEngine picks the runtime itself: Ollama in the Editor, LiteRT-LM on Android.
            InferenceEngineBase engine = go.AddComponent<GemmaEngine>();
            SetPrivateField(engine, "_ollamaUrl", _ollamaUrl);
            SetPrivateField(engine, "_ollamaModel", _ollamaModel);

            // Chat UI (creates its own Canvas).
            var chatUI = go.AddComponent<GemmaChatUI>();

            // Chat manager.
            var manager = go.AddComponent<GemmaChatManager>();

            // The manager finds its references via GetComponent on the same GO.
            // We need to set the serialized field for _chatUI via reflection
            // since it's a runtime setup.
            SetPrivateField(manager, "_chatUI", chatUI);
            SetPrivateField(engine, "_modelFileName", _modelFile);
            SetPrivateField(engine, "_config", _config);
            SetPrivateField(engine, "_loadOnStart", true);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var type = target.GetType();
            while (type != null)
            {
                var field = type.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
            Debug.LogWarning($"[Bootstrap] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
