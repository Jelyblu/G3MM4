using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Shared UI-builder helpers used by editor tools that assemble a UI
    /// hierarchy programmatically (TranslationUISetup, InterrogationUISetup,
    /// Room404FlowSetup, …). Every method returns the created
    /// <see cref="GameObject"/> so callers can chain further tweaks.
    ///
    /// Note: per AGENTS-unity-base §2.2 the long-term goal is to move
    /// scenes/prefabs off code-generated UI onto hand-authored prefabs.
    /// This factory keeps the existing flow supported until that migration.
    /// </summary>
    public static class EditorUIFactory
    {
        /// <summary>Create a solid-colour Image node.</summary>
        public static GameObject CreateUIElement(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        /// <summary>Create a centred TextMeshProUGUI label.</summary>
        public static GameObject CreateText(string name, Transform parent, string text, int size, Color color,
                                            FontStyles style = FontStyles.Normal,
                                            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            return go;
        }

        /// <summary>Create a coloured Button with a centred label child.</summary>
        public static GameObject CreateButton(string name, Transform parent, string label, Color color)
        {
            GameObject go = CreateUIElement(name, parent, color);
            go.AddComponent<Button>();
            GameObject text = CreateText("Label", go.transform, label, 18, Color.white);
            Stretch(text.GetComponent<RectTransform>());
            return go;
        }

        /// <summary>Add a GridLayoutGroup + ContentSizeFitter tuned for a word-tile grid.</summary>
        public static void SetupGridLayout(GameObject go, Vector2 cellSize, Vector2 spacing)
        {
            var grid = go.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = spacing;
            grid.childAlignment = TextAnchor.MiddleCenter;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Anchor a RectTransform to fill its parent, with optional uniform padding.</summary>
        public static void Stretch(RectTransform rt, float padding = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        /// <summary>Anchor a RectTransform to explicit corners with pivot, position, and size.</summary>
        public static void SetAnchored(RectTransform rt,
            float aMinX, float aMinY, float aMaxX, float aMaxY,
            Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(aMinX, aMinY);
            rt.anchorMax = new Vector2(aMaxX, aMaxY);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
