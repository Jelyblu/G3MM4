using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Detective.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Detective
{
    /// <summary>
    /// Builds <c>Assets/Gemma/Prefabs/UI/DetectiveCommunicatorUI.prefab</c>:
    /// its own overlay canvas with a MARIUS button and the communicator
    /// window, so it can be dropped into any case scene without touching
    /// that scene's builder. UI text is Spanish (internal UI, GDD §3).
    /// </summary>
    public static class DetectiveCommunicatorPrefabBuilder
    {
        internal const string PrefabsFolder = "Assets/Gemma/Prefabs/UI";
        internal const string PrefabPath = PrefabsFolder + "/DetectiveCommunicatorUI.prefab";

        private static readonly Color WindowColor = new Color(0.04f, 0.06f, 0.09f, 0.94f);
        private static readonly Color AccentColor = new Color(0.98f, 0.62f, 0.22f, 1f);
        private static readonly Color ButtonColor = new Color(0.12f, 0.2f, 0.3f, 1f);
        private static readonly Color TextColor = new Color(0.9f, 0.92f, 0.97f, 1f);

        [MenuItem("G3MM4/UI/Build Detective Communicator Prefab")]
        public static GameObject BuildAndSave()
        {
            EnsureFolder();
            var config = DetectiveCommunicatorSeeder.LoadOrCreateConfig();

            var root = new GameObject("DetectiveCommunicatorUI",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(AudioSource), typeof(DetectiveCommunicatorUI));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.GetComponent<AudioSource>().playOnAwake = false;

            var openButton = Room404UIFactory.CreateButton(root.transform, "OpenButton",
                Room404UIFactory.Anchored(1f, 0f, 1f, 0f, -140f, 70f, 240f, 64f), "MARIUS", AccentColor);

            var window = Room404UIFactory.CreatePanel(root.transform, "Window",
                Room404UIFactory.Anchored(1f, 0f, 1f, 0f, -400f, 400f, 720f, 560f));
            var windowImage = window.GetComponent<Image>();
            windowImage.color = WindowColor;
            windowImage.raycastTarget = true;

            var header = Text(window, "Header", Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -30f, -40f, 40f),
                "COMUNICADOR · MARIUS", 22, FontStyles.Bold, TextAlignmentOptions.Left);
            header.color = AccentColor;
            var closeButton = Room404UIFactory.CreateButton(window, "CloseButton",
                Room404UIFactory.Anchored(1f, 1f, 1f, 1f, -36f, -30f, 52f, 44f), "X", ButtonColor);

            var hints = Text(window, "HintsLabel", Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -68f, -40f, 28f),
                "Consultas: 3/3", 15, FontStyles.Normal, TextAlignmentOptions.Left);
            var question = Text(window, "QuestionLabel", Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -108f, -40f, 44f),
                "", 17, FontStyles.Italic, TextAlignmentOptions.Left);
            var answer = Text(window, "AnswerLabel", Room404UIFactory.StretchWithPadding(20f, 236f, 20f, 136f),
                "", 20, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            answer.fontSizeMin = 14f;
            answer.overflowMode = TextOverflowModes.Truncate;

            var acknowledge = Room404UIFactory.CreateButton(window, "AcknowledgeButton",
                Room404UIFactory.Anchored(0.5f, 0f, 0.5f, 0f, 0f, 196f, 280f, 52f), "ENTENDIDO", AccentColor);

            var quickButtons = new Button[3];
            for (int i = 0; i < quickButtons.Length; i++)
            {
                quickButtons[i] = Room404UIFactory.CreateButton(window, $"QuickButton{i + 1}",
                    Room404UIFactory.Anchored(0f, 0f, 0f, 0f, 130f + i * 230f, 128f, 220f, 52f), "", ButtonColor);
            }

            var input = BuildInputField(window);
            var send = Room404UIFactory.CreateButton(window, "SendButton",
                Room404UIFactory.Anchored(1f, 0f, 1f, 0f, -90f, 52f, 140f, 56f), "ENVIAR", ButtonColor);

            var so = new SerializedObject(root.GetComponent<DetectiveCommunicatorUI>());
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_window").objectReferenceValue = window.gameObject;
            so.FindProperty("_openButton").objectReferenceValue = openButton;
            so.FindProperty("_closeButton").objectReferenceValue = closeButton;
            so.FindProperty("_questionLabel").objectReferenceValue = question;
            so.FindProperty("_answerLabel").objectReferenceValue = answer;
            so.FindProperty("_hintsLabel").objectReferenceValue = hints;
            so.FindProperty("_input").objectReferenceValue = input;
            so.FindProperty("_sendButton").objectReferenceValue = send;
            so.FindProperty("_acknowledgeButton").objectReferenceValue = acknowledge;
            so.FindProperty("_typingAudioSource").objectReferenceValue = root.GetComponent<AudioSource>();
            var quickList = so.FindProperty("_quickButtons");
            quickList.arraySize = quickButtons.Length;
            for (int i = 0; i < quickButtons.Length; i++)
                quickList.GetArrayElementAtIndex(i).objectReferenceValue = quickButtons[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, Room404UIFactory.RectSpec rect,
            string text, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            var label = Room404UIFactory.CreateText(parent, name, rect, text, size, style, alignment);
            label.color = TextColor;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        private static TMP_InputField BuildInputField(Transform parent)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Room404UIFactory.ApplyRect(rt, Room404UIFactory.Anchored(0f, 0f, 1f, 0f, -80f, 52f, -200f, 56f));
            go.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.15f, 1f);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            var vpRT = viewport.GetComponent<RectTransform>();
            vpRT.SetParent(rt, false);
            EditorUIFactory.Stretch(vpRT);
            vpRT.offsetMin = new Vector2(12f, 0f);
            vpRT.offsetMax = new Vector2(-12f, 0f);

            var text = EditorUIFactory.CreateText("Text", vpRT, "", 18, TextColor,
                FontStyles.Normal, TextAlignmentOptions.MidlineLeft).GetComponent<TextMeshProUGUI>();
            EditorUIFactory.Stretch(text.rectTransform);
            var placeholder = EditorUIFactory.CreateText("Placeholder", vpRT, "Pregúntale a Marius...", 18,
                new Color(0.5f, 0.56f, 0.65f, 0.6f), FontStyles.Italic, TextAlignmentOptions.MidlineLeft)
                .GetComponent<TextMeshProUGUI>();
            EditorUIFactory.Stretch(placeholder.rectTransform);

            var input = go.GetComponent<TMP_InputField>();
            input.textViewport = vpRT;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = text.font;
            input.lineType = TMP_InputField.LineType.SingleLine;
            return input;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(PrefabsFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma")) AssetDatabase.CreateFolder("Assets", "Gemma");
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Prefabs")) AssetDatabase.CreateFolder("Assets/Gemma", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Gemma/Prefabs", "UI");
        }
    }
}
