using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Interrogation
{
    /// <summary>
    /// Editor tool: builds a scene containing the interrogation UI wired to
    /// an Ollama engine and Aegis-7 <see cref="NPCProfile"/>. Section
    /// builders live in <see cref="InterrogationHeaderBuilder"/> and
    /// <see cref="InterrogationLayoutBuilder"/>; UI primitives in
    /// <see cref="EditorUIFactory"/>.
    /// </summary>
    public static class InterrogationUISetup
    {
        [MenuItem("Gemma/Create Interrogation UI Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var canvasGo = CreateCanvas();
            var canvasRT = canvasGo.GetComponent<RectTransform>();

            EditorUIFactory.Stretch(EditorUIFactory
                .CreateUIElement("Background", canvasRT, new Color(0.01f, 0.01f, 0.03f, 1f))
                .GetComponent<RectTransform>());

            var panel = CreateMainPanel(canvasRT);
            var panelRT = panel.GetComponent<RectTransform>();

            var header = InterrogationHeaderBuilder.Build(panelRT);
            var chat = InterrogationLayoutBuilder.BuildChatArea(panelRT);
            var tokens = InterrogationLayoutBuilder.BuildTokensPanel(panelRT);
            var input = InterrogationLayoutBuilder.BuildInputBar(panelRT);
            InterrogationLayoutBuilder.BuildFooter(panelRT);

            var (engineGo, gameUI) = CreateEngineAndUI();
            WireGameUI(gameUI, canvasGo, header, chat, tokens, input);
            LoadPrefabReferences(gameUI);

            EditorSceneManager.SaveScene(scene, "Assets/Gemma/Scenes/Test/InterrogationTest.unity");
            Debug.Log("[InterrogationUISetup] Scene created!");
        }

        // ── Setup ────────────────────────────────────────────────────────

        private static GameObject CreateCanvas()
        {
            var go = new GameObject("InterrogationUI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreateMainPanel(RectTransform parent)
        {
            var panel = EditorUIFactory.CreateUIElement("MainPanel", parent, new Color(0.03f, 0.04f, 0.08f, 0.95f));
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1300, 900);

            var border = EditorUIFactory.CreateUIElement("Border", rt, new Color(0f, 0.8f, 1f, 0.12f));
            EditorUIFactory.Stretch(border.GetComponent<RectTransform>());
            border.GetComponent<Image>().raycastTarget = false;
            return panel;
        }

        private static (GameObject engineGo, InterrogationGameUI gameUI) CreateEngineAndUI()
        {
            var go = new GameObject("InferenceEngine");
            var ollama = go.AddComponent<GemmaEngine>();
            SetField(ollama, "_ollamaUrl", "http://localhost:11434");
            SetField(ollama, "_ollamaModel", "gemma4:e2b");
            SetField(ollama, "_loadOnStart", true);

            var ui = go.AddComponent<InterrogationGameUI>();
            return (go, ui);
        }

        // ── Wiring ───────────────────────────────────────────────────────

        private static void WireGameUI(
            InterrogationGameUI gameUI, GameObject canvasGo,
            InterrogationHeaderBuilder.Handles header,
            InterrogationLayoutBuilder.ChatHandles chat,
            Transform tokensContainer,
            InterrogationLayoutBuilder.InputBarHandles input)
        {
            var aegis = AssetDatabase.LoadAssetAtPath<NPCProfile>("Assets/Gemma/Data/NPCs/Aegis-7.asset");
            if (aegis != null) SetField(gameUI, "_npcProfile", aegis);

            SetField(gameUI, "_titleLabel", header.Title);
            SetField(gameUI, "_npcNameLabel", header.NpcName);
            SetField(gameUI, "_statusLabel", header.Status);
            SetField(gameUI, "_cooperationBar", header.CoopSlider);
            SetField(gameUI, "_cooperationFill", header.CoopFill);
            SetField(gameUI, "_cooperationLabel", header.CoopPercent);
            SetField(gameUI, "_chatScroll", chat.ScrollRect);
            SetField(gameUI, "_chatContent", chat.Content);
            SetField(gameUI, "_tokensContainer", tokensContainer);
            SetField(gameUI, "_inputField", input.Input);
            SetField(gameUI, "_sendButton", input.SendButton);
            SetField(gameUI, "_stopButton", input.StopButton);
            SetField(gameUI, "_uiRoot", canvasGo);
        }

        private static void LoadPrefabReferences(InterrogationGameUI gameUI)
        {
            var chatBubble = AssetDatabase.LoadAssetAtPath<ChatBubble>(
                "Assets/Gemma/Prefabs/UI/ChatBubble.prefab");
            var helpToken = AssetDatabase.LoadAssetAtPath<HelpTokenTile>(
                "Assets/Gemma/Prefabs/UI/HelpTokenTile.prefab");
            SetField(gameUI, "_chatBubblePrefab", chatBubble);
            SetField(gameUI, "_helpTokenPrefab", helpToken);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var t = target.GetType();
            while (t != null)
            {
                var f = t.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f != null) { f.SetValue(target, value); return; }
                t = t.BaseType;
            }
        }
    }
}
