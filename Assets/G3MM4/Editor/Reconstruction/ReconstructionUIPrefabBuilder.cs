using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Reconstruction.Runtime.UI;
using G3MM4.Gameplay.Translation.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Reconstruction
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Prefabs/UI/ReconstructionUI.prefab</c>: an overlay
    /// canvas with the "Modo Simulación" panel and every
    /// <see cref="ReconstructionGameUI"/> reference wired. Reuses the
    /// translation <c>WordTile.prefab</c> so both minigames drag the same tiles.
    /// Safe to re-run: it only rewrites the prefab file, never the open scene.
    /// </summary>
    public static class ReconstructionUIPrefabBuilder
    {
        internal const string PrefabFolder = "Assets/Gemma/Prefabs/UI";
        internal const string PrefabPath = PrefabFolder + "/ReconstructionUI.prefab";
        private const string WordTilePrefabPath = PrefabFolder + "/WordTile.prefab";

        private static readonly Color Cyan = new Color(0f, 1f, 1f, 1f);
        private static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.12f, 0.95f);
        private static readonly Color ZoneColor = new Color(0.03f, 0.04f, 0.08f, 1f);

        [MenuItem("G3MM4/UI/Build Reconstruction UI Prefab")]
        public static GameObject BuildAndSave()
        {
            var tilePrefab = AssetDatabase.LoadAssetAtPath<WordTile>(WordTilePrefabPath);
            if (tilePrefab == null)
            {
                Debug.LogError($"[ReconstructionUIPrefabBuilder] {WordTilePrefabPath} not found. Run 'Gemma/Setup Translation UI' once to create it.");
                return null;
            }

            GameObject root = CreateCanvasRoot();
            var ui = root.AddComponent<ReconstructionGameUI>();

            var panelRoot = EditorUIFactory.CreateUIElement("Panel", root.transform, new Color(0f, 0f, 0f, 0.75f));
            EditorUIFactory.Stretch(panelRoot.GetComponent<RectTransform>());
            var main = BuildMainPanel(panelRoot.transform);

            var title = TopText(main, "Title", "RECONSTRUCCIÓN DE ESCENA", 34, Cyan, -40f, 50f);
            var instruction = TopText(main, "Instruction", "Instrucción del puzzle", 20, new Color(0.8f, 0.85f, 0.9f, 1f), -95f, 60f);
            var tracer = BuildTracerBar(main);
            var simulation = BuildSimulationArea(main);
            var verdict = TopText(main, "Verdict", string.Empty, 20, new Color(1f, 0.8f, 0.4f, 1f), -280f, 70f);

            var answerZone = BuildDropZone(main, "AnswerZone", 0.5f, new Vector2(0f, -20f), new Vector2(950f, 130f));
            var bankZone = BuildDropZone(main, "WordBank", 0f, new Vector2(0f, 120f), new Vector2(950f, 180f));

            var retry = BottomButton(main, "RetryButton", "REINTENTAR", new Color(0.2f, 0.4f, 0.8f, 1f), -260f);
            var check = BottomButton(main, "CheckButton", "SIMULAR", new Color(0f, 0.8f, 0.4f, 1f), 0f);
            var close = BottomButton(main, "CloseButton", "CERRAR", new Color(0.45f, 0.15f, 0.2f, 1f), 260f);

            var so = new SerializedObject(ui);
            so.FindProperty("_panelRoot").objectReferenceValue = panelRoot;
            so.FindProperty("_titleLabel").objectReferenceValue = title;
            so.FindProperty("_instructionLabel").objectReferenceValue = instruction;
            so.FindProperty("_simulationLabel").objectReferenceValue = simulation;
            so.FindProperty("_verdictLabel").objectReferenceValue = verdict;
            so.FindProperty("_answerZone").objectReferenceValue = answerZone;
            so.FindProperty("_bankZone").objectReferenceValue = bankZone;
            so.FindProperty("_checkButton").objectReferenceValue = check;
            so.FindProperty("_retryButton").objectReferenceValue = retry;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_wordTilePrefab").objectReferenceValue = tilePrefab;
            so.FindProperty("_tracerBar").objectReferenceValue = tracer;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ReconstructionUIPrefabBuilder] Prefab written to {PrefabPath}.");
            return prefab;
        }

        private static GameObject CreateCanvasRoot()
        {
            var go = new GameObject("ReconstructionUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the case HUD (40) and translation (60) so it can open over them.
            canvas.sortingOrder = 70;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static Transform BuildMainPanel(Transform parent)
        {
            var panel = EditorUIFactory.CreateUIElement("MainPanel", parent, PanelColor);
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(1100f, 840f);
            var border = EditorUIFactory.CreateUIElement("Border", panel.transform, new Color(0f, 1f, 1f, 0.3f));
            EditorUIFactory.Stretch(border.GetComponent<RectTransform>(), -2f);
            border.transform.SetAsFirstSibling();
            return panel.transform;
        }

        private static TextMeshProUGUI TopText(Transform parent, string name, string text, int size, Color color, float y, float height)
        {
            var go = EditorUIFactory.CreateText(name, parent, text, size, color);
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f,
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1000f, height));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Slider BuildTracerBar(Transform parent)
        {
            var go = new GameObject("TracerBar", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f,
                new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(900f, 12f));
            EditorUIFactory.Stretch(EditorUIFactory
                .CreateUIElement("Background", go.transform, new Color(0.1f, 0.1f, 0.1f, 1f))
                .GetComponent<RectTransform>());

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            EditorUIFactory.Stretch(fillArea.GetComponent<RectTransform>());
            var fill = EditorUIFactory.CreateUIElement("Fill", fillArea.transform, Cyan);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.interactable = false;
            slider.value = 1f;
            return slider;
        }

        // The hologram line: replays exactly the sentence the player built.
        private static TextMeshProUGUI BuildSimulationArea(Transform parent)
        {
            var area = EditorUIFactory.CreateUIElement("SimulationArea", parent, new Color(0f, 0.25f, 0.3f, 0.35f));
            EditorUIFactory.SetAnchored(area.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f,
                new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(950f, 80f));
            var text = EditorUIFactory.CreateText("SimulationLine", area.transform, "SIMULACIÓN: sin datos.", 24, Cyan,
                FontStyles.Italic);
            EditorUIFactory.Stretch(text.GetComponent<RectTransform>(), 12f);
            return text.GetComponent<TextMeshProUGUI>();
        }

        private static WordDropZone BuildDropZone(Transform parent, string name, float anchorY, Vector2 pos, Vector2 size)
        {
            var go = EditorUIFactory.CreateUIElement(name, parent, ZoneColor);
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, anchorY, 0.5f, anchorY,
                new Vector2(0.5f, anchorY), pos, size);
            var zone = go.AddComponent<WordDropZone>();
            EditorUIFactory.SetupGridLayout(go, new Vector2(150f, 50f), new Vector2(10f, 10f));
            return zone;
        }

        private static Button BottomButton(Transform parent, string name, string label, Color color, float x)
        {
            var go = EditorUIFactory.CreateButton(name, parent, label, color);
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f,
                new Vector2(0.5f, 0f), new Vector2(x, 30f), new Vector2(220f, 60f));
            return go.GetComponent<Button>();
        }
    }
}
