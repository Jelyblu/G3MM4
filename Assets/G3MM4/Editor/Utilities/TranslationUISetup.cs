using G3MM4.Gameplay.Inference.Runtime;
using G3MM4.Gameplay.Translation.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Editor tool: builds the translation minigame UI hierarchy in the
    /// current scene, wires the serialized references on
    /// <see cref="TranslationGameUI"/>, and saves the result as a prefab.
    /// UI-node creation is delegated to <see cref="EditorUIFactory"/>.
    /// </summary>
    public static class TranslationUISetup
    {
        [MenuItem("Gemma/Setup Translation UI")]
        public static void SetupUI()
        {
            GameObject canvasGo = CreateCanvasRoot();
            EditorUIFactory.Stretch(EditorUIFactory
                .CreateUIElement("Background", canvasGo.transform, new Color(0.02f, 0.02f, 0.05f, 1f))
                .GetComponent<RectTransform>());

            GameObject mainPanel = CreateMainPanel(canvasGo.transform);
            GameObject title = BuildHeader(mainPanel.transform, out GameObject status);
            Slider slider = BuildTracerBar(mainPanel.transform);
            GameObject sourceText = BuildSourceArea(mainPanel.transform);
            WordDropZone answerZone = BuildDropZone(mainPanel.transform, "AnswerZone", pos: new Vector2(0, 0), size: new Vector2(950, 140), anchor: 0.5f);
            WordDropZone bankZone   = BuildDropZone(mainPanel.transform, "WordBank",   pos: new Vector2(0, 160), size: new Vector2(950, 200), anchor: 0f);

            GameObject checkBtnGo = EditorUIFactory.CreateButton("CheckButton", mainPanel.transform, "DECODE", new Color(0f, 0.8f, 0.4f, 1f));
            EditorUIFactory.SetAnchored(checkBtnGo.GetComponent<RectTransform>(), 0.5f, 0, 0.5f, 0, new Vector2(0.5f, 0), new Vector2(120, 60), new Vector2(200, 60));
            GameObject newBtnGo = EditorUIFactory.CreateButton("NewButton", mainPanel.transform, "NEXT_TARGET", new Color(0.2f, 0.4f, 0.8f, 1f));
            EditorUIFactory.SetAnchored(newBtnGo.GetComponent<RectTransform>(), 0.5f, 0, 0.5f, 0, new Vector2(0.5f, 0), new Vector2(-120, 60), new Vector2(200, 60));

            GameObject resultPanel = BuildResultPanel(mainPanel.transform, out GameObject resLabel, out GameObject solLabel);
            WordTile wordTile = BuildWordTileTemplate(canvasGo.transform);

            canvasGo.AddComponent<GemmaEngine>();
            TranslationGameUI gameUI = canvasGo.AddComponent<TranslationGameUI>();
            WireReferences(gameUI, title, sourceText, status, resLabel, solLabel,
                           answerZone, bankZone, checkBtnGo, newBtnGo, resultPanel, slider, wordTile);

            SavePrefabs(canvasGo, wordTile, gameUI);
            Selection.activeGameObject = canvasGo;
            Debug.Log("Translation UI Setup Complete.");
        }

        // ── Section builders ─────────────────────────────────────────────

        private static GameObject CreateCanvasRoot()
        {
            var go = new GameObject("TranslationUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            return go;
        }

        private static GameObject CreateMainPanel(Transform parent)
        {
            var panel = EditorUIFactory.CreateUIElement("MainPanel", parent, new Color(0.05f, 0.07f, 0.12f, 0.9f));
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(1100, 800);

            var border = EditorUIFactory.CreateUIElement("Border", panel.transform, new Color(0f, 1f, 1f, 0.3f));
            EditorUIFactory.Stretch(border.GetComponent<RectTransform>(), -2);
            border.transform.SetAsFirstSibling();
            return panel;
        }

        private static GameObject BuildHeader(Transform parent, out GameObject status)
        {
            var title = EditorUIFactory.CreateText("Title", parent, "UNIFIED_DECODER_v2.4", 36, new Color(0f, 1f, 1f, 1f));
            EditorUIFactory.SetAnchored(title.GetComponent<RectTransform>(), 0, 1, 1, 1, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(0, 60));

            status = EditorUIFactory.CreateText("Status", parent, "SCANNING FOR INCOMING DATA...", 16, new Color(0.5f, 0.5f, 0.5f, 1f));
            EditorUIFactory.SetAnchored(status.GetComponent<RectTransform>(), 0, 1, 1, 1, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(0, 30));
            return title;
        }

        private static Slider BuildTracerBar(Transform parent)
        {
            var go = new GameObject("TracerBar", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var slider = go.GetComponent<Slider>();
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, 1, 0.5f, 1, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(900, 12));

            EditorUIFactory.Stretch(EditorUIFactory
                .CreateUIElement("Background", go.transform, new Color(0.1f, 0.1f, 0.1f, 1f))
                .GetComponent<RectTransform>());

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            EditorUIFactory.Stretch(fillArea.GetComponent<RectTransform>());
            var fill = EditorUIFactory.CreateUIElement("Fill", fillArea.transform, new Color(0f, 1f, 1f, 1f));
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.value = 1f;
            return slider;
        }

        private static GameObject BuildSourceArea(Transform parent)
        {
            var area = EditorUIFactory.CreateUIElement("SourceArea", parent, new Color(0f, 0f, 0f, 0.6f));
            var rt = area.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(950, 120);
            EditorUIFactory.SetAnchored(rt, 0.5f, 1, 0.5f, 1, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(950, 120));

            var sourceText = EditorUIFactory.CreateText("SourceText", area.transform, "--- INCOMING TRANSMISSION ---", 26, Color.white);
            EditorUIFactory.Stretch(sourceText.GetComponent<RectTransform>(), 20);
            return sourceText;
        }

        private static WordDropZone BuildDropZone(Transform parent, string name, Vector2 pos, Vector2 size, float anchor)
        {
            var go = EditorUIFactory.CreateUIElement(name, parent, new Color(0.03f, 0.04f, 0.08f, 1f));
            EditorUIFactory.SetAnchored(go.GetComponent<RectTransform>(), 0.5f, anchor, 0.5f, anchor, new Vector2(0.5f, anchor), pos, size);
            var zone = go.AddComponent<WordDropZone>();
            EditorUIFactory.SetupGridLayout(go, new Vector2(150, 50), new Vector2(10, 10));
            return zone;
        }

        private static GameObject BuildResultPanel(Transform parent, out GameObject resLabel, out GameObject solLabel)
        {
            var panel = EditorUIFactory.CreateUIElement("ResultPanel", parent, new Color(0, 0, 0, 0.9f));
            EditorUIFactory.Stretch(panel.GetComponent<RectTransform>());
            panel.SetActive(false);

            resLabel = EditorUIFactory.CreateText("ResultLabel", panel.transform, "SUCCESS", 48, new Color(0f, 1f, 0.5f, 1f));
            solLabel = EditorUIFactory.CreateText("SolutionLabel", panel.transform, "Correct answer here", 22, Color.gray);
            EditorUIFactory.SetAnchored(solLabel.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(900, 60));
            return panel;
        }

        private static WordTile BuildWordTileTemplate(Transform parent)
        {
            var go = new GameObject("WordTile_Template", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.SetActive(false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(150, 50);

            var tile = go.AddComponent<WordTile>();
            go.AddComponent<CanvasGroup>();
            var border = go.AddComponent<Image>();
            border.color = new Color(0f, 1f, 1f, 0.6f);

            var bg = EditorUIFactory.CreateUIElement("Bg", go.transform, new Color(0.08f, 0.10f, 0.18f, 1f));
            EditorUIFactory.Stretch(bg.GetComponent<RectTransform>(), 2);
            var lbl = EditorUIFactory.CreateText("Label", bg.transform, "WORD", 22, Color.white);
            EditorUIFactory.Stretch(lbl.GetComponent<RectTransform>(), 10);

            var so = new SerializedObject(tile);
            so.FindProperty("_bg").objectReferenceValue = bg.GetComponent<Image>();
            so.FindProperty("_border").objectReferenceValue = border;
            so.FindProperty("_label").objectReferenceValue = lbl.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedProperties();

            go.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = 80; le.minHeight = 44; le.preferredHeight = 44;
            return tile;
        }

        private static void WireReferences(
            TranslationGameUI gameUI,
            GameObject title, GameObject sourceText, GameObject status,
            GameObject resLabel, GameObject solLabel,
            WordDropZone answerZone, WordDropZone bankZone,
            GameObject checkBtn, GameObject newBtn, GameObject resultPanel,
            Slider tracerBar, WordTile wordTile)
        {
            var so = new SerializedObject(gameUI);
            so.FindProperty("_titleLabel").objectReferenceValue = title.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_sourceLabel").objectReferenceValue = sourceText.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_statusLabel").objectReferenceValue = status.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_resultLabel").objectReferenceValue = resLabel.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_solutionLabel").objectReferenceValue = solLabel.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_answerZone").objectReferenceValue = answerZone;
            so.FindProperty("_bankZone").objectReferenceValue = bankZone;
            so.FindProperty("_checkBtn").objectReferenceValue = checkBtn.GetComponent<Button>();
            so.FindProperty("_newBtn").objectReferenceValue = newBtn.GetComponent<Button>();
            so.FindProperty("_resultPanel").objectReferenceValue = resultPanel;
            so.FindProperty("_tracerBar").objectReferenceValue = tracerBar;
            so.FindProperty("_wordTilePrefab").objectReferenceValue = wordTile;
            so.ApplyModifiedProperties();
        }

        private static void SavePrefabs(GameObject canvasGo, WordTile wordTile, TranslationGameUI gameUI)
        {
            const string prefabDir = "Assets/Gemma/Prefabs/UI";
            if (!AssetDatabase.IsValidFolder(prefabDir))
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath, "Gemma/Prefabs/UI"));
                AssetDatabase.Refresh();
            }

            string tilePath = $"{prefabDir}/WordTile.prefab";
            GameObject tilePrefab = PrefabUtility.SaveAsPrefabAsset(wordTile.gameObject, tilePath);

            var so = new SerializedObject(gameUI);
            so.FindProperty("_wordTilePrefab").objectReferenceValue = tilePrefab.GetComponent<WordTile>();
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(canvasGo, $"{prefabDir}/TranslationUI.prefab");
        }
    }
}
