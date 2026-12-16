using G3MM4.Editor.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Interrogation
{
    /// <summary>
    /// Builds the header row of the Interrogation UI: title, NPC name,
    /// cooperation label/bar/percentage, and status line. Returns handles
    /// via out params so the parent scene builder can wire the runtime
    /// controller to them.
    /// </summary>
    public static class InterrogationHeaderBuilder
    {
        public struct Handles
        {
            public TextMeshProUGUI Title;
            public TextMeshProUGUI NpcName;
            public TextMeshProUGUI CoopPercent;
            public TextMeshProUGUI Status;
            public Slider CoopSlider;
            public Image CoopFill;
        }

        public static Handles Build(RectTransform panelRT)
        {
            var handles = new Handles();

            var header = EditorUIFactory.CreateUIElement("Header", panelRT, new Color(0.02f, 0.03f, 0.06f, 0.9f));
            var hRT = header.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0, 1); hRT.anchorMax = new Vector2(1, 1);
            hRT.pivot = new Vector2(0.5f, 1); hRT.sizeDelta = new Vector2(0, 80);

            handles.Title = TmpNoRaycast(
                EditorUIFactory.CreateText("Title", hRT, "[ INTERROGATION ROOM ]", 26,
                    new Color(0f, 0.9f, 1f, 0.9f), FontStyles.Bold, TextAlignmentOptions.MidlineLeft));
            var tRT = handles.Title.rectTransform;
            tRT.anchorMin = new Vector2(0, 0); tRT.anchorMax = new Vector2(0.5f, 1);
            tRT.offsetMin = new Vector2(25, 0); tRT.offsetMax = Vector2.zero;

            handles.NpcName = TmpNoRaycast(
                EditorUIFactory.CreateText("NpcName", hRT, "// SUSPECT: AEGIS-7", 14,
                    new Color(0.4f, 0.5f, 0.6f, 0.8f), FontStyles.Bold, TextAlignmentOptions.BottomLeft));
            var nnRT = handles.NpcName.rectTransform;
            nnRT.anchorMin = new Vector2(0, 0); nnRT.anchorMax = new Vector2(0.5f, 0.4f);
            nnRT.offsetMin = new Vector2(25, 5); nnRT.offsetMax = Vector2.zero;

            var coopLabel = TmpNoRaycast(
                EditorUIFactory.CreateText("CoopLabel", hRT, "COOPERATION:", 13,
                    new Color(0.5f, 0.6f, 0.7f, 0.8f), FontStyles.Bold, TextAlignmentOptions.MidlineRight));
            var clRT = coopLabel.rectTransform;
            clRT.anchorMin = new Vector2(0.55f, 0.55f); clRT.anchorMax = new Vector2(0.72f, 0.9f);
            clRT.offsetMin = Vector2.zero; clRT.offsetMax = Vector2.zero;

            handles.CoopSlider = BuildCoopSlider(hRT, out handles.CoopFill);

            handles.CoopPercent = TmpNoRaycast(
                EditorUIFactory.CreateText("CoopPercent", hRT, "50%", 14,
                    new Color(0f, 0.9f, 0.5f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineLeft));
            var cpRT = handles.CoopPercent.rectTransform;
            cpRT.anchorMin = new Vector2(0.955f, 0.55f); cpRT.anchorMax = new Vector2(1f, 0.85f);
            cpRT.offsetMin = Vector2.zero; cpRT.offsetMax = Vector2.zero;

            handles.Status = TmpNoRaycast(
                EditorUIFactory.CreateText("Status", hRT, "Type your message in English", 12,
                    new Color(0.4f, 0.5f, 0.6f, 0.7f), FontStyles.Italic, TextAlignmentOptions.MidlineRight));
            var sRT = handles.Status.rectTransform;
            sRT.anchorMin = new Vector2(0.55f, 0.05f); sRT.anchorMax = new Vector2(0.98f, 0.45f);
            sRT.offsetMin = Vector2.zero; sRT.offsetMax = Vector2.zero;

            return handles;
        }

        private static Slider BuildCoopSlider(RectTransform parent, out Image fill)
        {
            var go = new GameObject("CooperationBar", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var cbRT = go.GetComponent<RectTransform>();
            cbRT.anchorMin = new Vector2(0.72f, 0.55f); cbRT.anchorMax = new Vector2(0.95f, 0.85f);
            cbRT.offsetMin = Vector2.zero; cbRT.offsetMax = Vector2.zero;

            EditorUIFactory.Stretch(EditorUIFactory
                .CreateUIElement("Background", go.transform, new Color(0.05f, 0.05f, 0.1f, 1f))
                .GetComponent<RectTransform>());

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            EditorUIFactory.Stretch(fillArea.GetComponent<RectTransform>());
            var fillGo = EditorUIFactory.CreateUIElement("Fill", fillArea.transform, new Color(0f, 0.8f, 0.4f, 0.8f));
            EditorUIFactory.Stretch(fillGo.GetComponent<RectTransform>());
            fill = fillGo.GetComponent<Image>();

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.value = 0.5f;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            return slider;
        }

        private static TextMeshProUGUI TmpNoRaycast(GameObject go)
        {
            var t = go.GetComponent<TextMeshProUGUI>();
            t.raycastTarget = false;
            return t;
        }
    }
}
