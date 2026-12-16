using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Translation.Runtime.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace G3MM4.Editor.Interrogation
{
    /// <summary>
    /// Adds the difficulty assist panel (Easy lines / Medium word bank), the
    /// HACKEAR button and a hidden decoder to the open interrogation scene.
    /// Idempotent: parts that already exist are left alone.
    /// </summary>
    public static class InterrogationAssistUIBuilder
    {
        private const string DecoderPrefabPath = "Assets/Gemma/Prefabs/PrototypeUI/TranslationUI.prefab";

        private const string ButtonsSheet = "Assets/Gemma/Graphics/UI/Botones.png";
        private static readonly string[] OwnNodes = { "AssistArea", "AssistPanel", "HackButton" };

        [MenuItem("G3MM4/UI/Add Interrogation Assist + Hack (safe)")]
        public static void AddToOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty) { Debug.LogError("[InterrogationAssistUIBuilder] Save or discard the open scene first."); return; }
            var ui = Object.FindFirstObjectByType<InterrogationGameUI>(FindObjectsInactive.Include);
            if (ui == null) { Debug.LogError("[InterrogationAssistUIBuilder] No InterrogationGameUI in the open scene."); return; }

            var decoder = EnsureDecoder(ui);
            Build(ui, decoder);
            FixEventSystemModule();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Replaces this builder's own nodes, so re-running it restyles an older version.</summary>
        public static void Build(InterrogationGameUI ui, TranslationGameUI decoder)
        {
            var so = new SerializedObject(ui);
            var chat = (ScrollRect)so.FindProperty("_chatScroll").objectReferenceValue;
            var send = (Button)so.FindProperty("_sendButton").objectReferenceValue;
            var stop = (Button)so.FindProperty("_stopButton").objectReferenceValue;
            var mainPanel = chat.transform.parent;
            RemoveOwnNodes(mainPanel);
            if (send != null) RemoveOwnNodes(send.transform.parent);

            InterrogationAssistStyle.BuildAssistArea(mainPanel, ui, (RectTransform)chat.transform,
                mainPanel.Find("TokensLabel"), mainPanel.Find("TokensPanel"), stop,
                so.FindProperty("_helpTokenPrefab").objectReferenceValue);
            if (send != null) BuildHackButton(send, ui, decoder);
        }

        private static void RemoveOwnNodes(Transform parent)
        {
            foreach (var name in OwnNodes)
            {
                var old = parent.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
        }

        // A copy of SEND keeps its frame, click sound and layout; only the colour and text change.
        private static void BuildHackButton(Button send, InterrogationGameUI ui, TranslationGameUI decoder)
        {
            var go = Object.Instantiate(send.gameObject, send.transform.parent);
            go.name = "HackButton";
            go.transform.SetSiblingIndex(send.transform.GetSiblingIndex());
            var button = go.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            var image = go.GetComponent<Image>();
            var purple = Room404UIFactory.LoadSprite(ButtonsSheet, "Botones_2");
            if (purple != null) image.sprite = purple;
            var label = go.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "> HACKEAR";
            var le = go.GetComponent<LayoutElement>();
            if (le != null) { le.preferredWidth = Mathf.Max(le.preferredWidth, 150f); le.minWidth = Mathf.Max(le.minWidth, 150f); }

            var input = send.transform.parent.GetComponentInChildren<TMP_InputField>(true);
            var inputLe = input != null ? input.GetComponent<LayoutElement>() : null;
            if (inputLe != null && inputLe.preferredWidth > 900f) inputLe.preferredWidth -= 160f;

            var hack = go.AddComponent<InterrogationHackButton>();
            var hso = new SerializedObject(hack);
            hso.FindProperty("_interrogation").objectReferenceValue = ui;
            hso.FindProperty("_decoder").objectReferenceValue = decoder;
            hso.ApplyModifiedPropertiesWithoutUndo();
        }

        public static TranslationGameUI EnsureDecoder(InterrogationGameUI ui)
        {
            int above = ui.GetComponentInChildren<Canvas>(true) is Canvas c ? c.sortingOrder + 10 : 20;
            var existing = Object.FindFirstObjectByType<TranslationGameUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                var canvas = existing.GetComponent<Canvas>();
                if (canvas != null && canvas.sortingOrder < above) canvas.sortingOrder = above;
                return existing;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DecoderPrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "DecoderUI";
            go.GetComponent<Canvas>().sortingOrder = above;
            var decoder = go.GetComponent<TranslationGameUI>();
            var so = new SerializedObject(decoder);
            so.FindProperty("_hideCanvasOnAwake").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return decoder;
        }

        private static void FixEventSystemModule()
        {
#if ENABLE_INPUT_SYSTEM
            foreach (var legacy in Object.FindObjectsByType<StandaloneInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
            {
                var go = legacy.gameObject;
                Object.DestroyImmediate(legacy);
                if (go.GetComponent<InputSystemUIInputModule>() == null) go.AddComponent<InputSystemUIInputModule>();
            }
#endif
        }
    }
}
