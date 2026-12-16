using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Interrogation.Runtime.UI;

namespace G3MM4.Editor.Interrogation
{
    /// <summary>
    /// Builds the assist area by copying the look of what already sits in
    /// the interrogation room: the "// AVAILABLE TOKENS" label and panel,
    /// the help-token tiles and the STOP button. Copying instead of picking
    /// colours keeps it in step if those are restyled.
    /// </summary>
    internal static class InterrogationAssistStyle
    {
        private const float AssistBottom = 185f;
        private const float AssistTop = 310f;
        private static readonly Color TileColor = new Color(0.05f, 0.06f, 0.12f, 0.85f);
        private static readonly Color AccentColor = new Color(0f, 0.9f, 1f, 0.9f);
        private static readonly Color TextColor = new Color(0.85f, 0.85f, 0.9f, 1f);

        public static void BuildAssistArea(Transform mainPanel, InterrogationGameUI ui, RectTransform chat,
            Transform tokensLabel, Transform tokensPanel, Button stop, Object tilePrefab)
        {
            var area = new GameObject("AssistArea", typeof(RectTransform));
            area.transform.SetParent(mainPanel, false);
            area.transform.SetSiblingIndex(chat.GetSiblingIndex() + 1);
            EditorUIFactory.Stretch((RectTransform)area.transform);

            var status = tokensLabel != null
                ? Object.Instantiate(tokensLabel.gameObject, area.transform)
                : EditorUIFactory.CreateText("x", area.transform, "", 12, AccentColor, FontStyles.Bold, TextAlignmentOptions.Left);
            status.name = "AssistLabel";
            var srt = (RectTransform)status.transform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f);
            srt.offsetMin = new Vector2(30f, AssistTop + 5f); srt.offsetMax = new Vector2(-30f, AssistTop + 23f);
            var statusText = status.GetComponent<TextMeshProUGUI>();
            statusText.text = "// AYUDA";
            statusText.color = new Color(0f, 0.9f, 1f, 0.7f);

            var panel = EditorUIFactory.CreateUIElement("AssistPanel", area.transform, TileColor);
            CopyLook(tokensPanel, panel);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = new Vector2(0f, 0f); prt.anchorMax = new Vector2(1f, 0f);
            prt.offsetMin = new Vector2(15f, AssistBottom); prt.offsetMax = new Vector2(-15f, AssistTop);

            var phrases = Area("PhrasesPanel", panel.transform);
            var layout = phrases.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 5f; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            var buttons = new Button[3];
            for (int i = 0; i < 3; i++) buttons[i] = PhraseButton(phrases.transform, i, tilePrefab);

            var bank = Area("WordBankPanel", panel.transform);
            var grid = new GameObject("WordBankGrid", typeof(RectTransform));
            grid.transform.SetParent(bank.transform, false);
            var grt = (RectTransform)grid.transform;
            grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = Vector2.zero; grt.offsetMax = new Vector2(-165f, 0f);
            var gl = grid.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(120f, 46f); gl.spacing = new Vector2(8f, 8f);

            var delete = stop != null
                ? Object.Instantiate(stop.gameObject, bank.transform)
                : EditorUIFactory.CreateButton("x", bank.transform, "", Color.white);
            delete.name = "DeleteWordButton";
            delete.SetActive(true);
            var del = delete.GetComponent<Button>();
            del.onClick = new Button.ButtonClickedEvent();
            var le = delete.GetComponent<LayoutElement>();
            if (le != null) Object.DestroyImmediate(le);
            var drt = (RectTransform)delete.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(1f, 0.5f); drt.pivot = new Vector2(1f, 0.5f);
            drt.anchoredPosition = Vector2.zero; drt.sizeDelta = new Vector2(150f, 46f);
            var delLabel = delete.GetComponentInChildren<TextMeshProUGUI>(true);
            if (delLabel != null) delLabel.text = "< BORRAR";

            var assist = area.AddComponent<InterrogationAssistController>();
            var aso = new SerializedObject(assist);
            aso.FindProperty("_interrogation").objectReferenceValue = ui;
            aso.FindProperty("_phrasesPanel").objectReferenceValue = phrases;
            var arr = aso.FindProperty("_phraseButtons");
            arr.arraySize = 3;
            for (int i = 0; i < 3; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            aso.FindProperty("_wordBankPanel").objectReferenceValue = bank;
            aso.FindProperty("_wordBankContainer").objectReferenceValue = grid.transform;
            aso.FindProperty("_wordTilePrefab").objectReferenceValue = tilePrefab;
            aso.FindProperty("_deleteWordButton").objectReferenceValue = del;
            aso.FindProperty("_assistStatusLabel").objectReferenceValue = statusText;
            aso.FindProperty("_panelBackground").objectReferenceValue = panel;
            aso.FindProperty("_chatArea").objectReferenceValue = chat;
            aso.ApplyModifiedPropertiesWithoutUndo();
        }

        // Same recipe as a help-token tile: dark plate, coloured bar on the left, light text.
        private static Button PhraseButton(Transform parent, int index, Object tilePrefab)
        {
            var go = EditorUIFactory.CreateUIElement($"PhraseOption{index + 1}", parent, TileColor);
            var button = go.AddComponent<Button>();
            var tileButton = (tilePrefab as Component) != null ? ((Component)tilePrefab).GetComponent<Button>() : null;
            if (tileButton != null) button.colors = tileButton.colors;

            var bar = EditorUIFactory.CreateUIElement("Accent", go.transform, AccentColor);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f); brt.sizeDelta = new Vector2(4f, -8f); brt.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().raycastTarget = false;

            var label = EditorUIFactory.CreateText("Label", go.transform, "...", 16, TextColor,
                FontStyles.Normal, TextAlignmentOptions.Left);
            var lrt = (RectTransform)label.transform;
            EditorUIFactory.Stretch(lrt);
            lrt.offsetMin = new Vector2(18f, 0f); lrt.offsetMax = new Vector2(-10f, 0f);
            label.GetComponent<TextMeshProUGUI>().raycastTarget = false;
            return button;
        }

        private static GameObject Area(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            EditorUIFactory.Stretch(rt);
            rt.offsetMin = new Vector2(10f, 8f); rt.offsetMax = new Vector2(-10f, -8f);
            return go;
        }

        private static void CopyLook(Transform from, GameObject to)
        {
            if (from == null) return;
            var src = from.GetComponent<Image>();
            if (src != null) to.GetComponent<Image>().color = src.color;
            var outline = from.GetComponent<Outline>();
            if (outline != null)
            {
                var o = to.AddComponent<Outline>();
                o.effectColor = outline.effectColor;
                o.effectDistance = outline.effectDistance;
            }
        }
    }
}
