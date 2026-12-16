using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Sprite-based UI factory used by the Room 404 setup. Every panel,
    /// image, chip, text, and button in the Room 404 scene is created via
    /// these methods so the visual style stays consistent. Also owns the
    /// <see cref="RectSpec"/> layout descriptor and the <see cref="LoadSprite"/>
    /// atlas helper.
    /// </summary>
    public static class Room404UIFactory
    {
        // ── Rect layout ─────────────────────────────────────────────────

        public readonly struct RectSpec
        {
            public RectSpec(Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
            {
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                Position = position;
                Size = size;
            }
            public Vector2 AnchorMin { get; }
            public Vector2 AnchorMax { get; }
            public Vector2 Position { get; }
            public Vector2 Size { get; }
        }

        public static RectSpec StretchFull() =>
            new RectSpec(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // ApplyRect writes anchoredPosition/sizeDelta with a centred pivot, so padding has to be
        // converted: the old version passed the paddings straight through, which shifted the
        // node by (left, bottom) instead of insetting it (the Lobby briefing sat in the header).
        public static RectSpec StretchWithPadding(float left, float bottom, float right, float top) =>
            new RectSpec(Vector2.zero, Vector2.one,
                new Vector2((left - right) / 2f, (bottom - top) / 2f),
                new Vector2(-(left + right), -(bottom + top)));

        public static RectSpec Anchored(
            float anchorMinX, float anchorMinY, float anchorMaxX, float anchorMaxY,
            float posX, float posY, float sizeX, float sizeY) =>
            new RectSpec(
                new Vector2(anchorMinX, anchorMinY),
                new Vector2(anchorMaxX, anchorMaxY),
                new Vector2(posX, posY),
                new Vector2(sizeX, sizeY));

        public static void ApplyRect(RectTransform rt, RectSpec spec)
        {
            rt.anchorMin = spec.AnchorMin;
            rt.anchorMax = spec.AnchorMax;
            rt.anchoredPosition = spec.Position;
            rt.sizeDelta = spec.Size;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        // ── Nodes ────────────────────────────────────────────────────────

        public static RectTransform CreatePanel(Transform parent, string name, RectSpec rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            ApplyRect(rt, rect);
            go.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        public static RectTransform CreateSpritePanel(
            Transform parent, string name, RectSpec rect,
            string assetPath, string spriteName, Color color, Image.Type imageType)
        {
            var rt = CreatePanel(parent, name, rect);
            var image = rt.GetComponent<Image>();
            var sprite = LoadSprite(assetPath, spriteName);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = imageType;
                image.pixelsPerUnitMultiplier = 1f;
            }
            image.color = color;
            return rt;
        }

        public static Image CreateSpriteImage(
            Transform parent, string name, RectSpec rect,
            string assetPath, string spriteName, Color color, bool preserveAspect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            ApplyRect(rt, rect);

            var image = go.GetComponent<Image>();
            image.sprite = LoadSprite(assetPath, spriteName);
            image.type = Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static RectTransform CreateStatusChip(
            Transform parent, string name, RectSpec rect,
            string iconPath, string iconSpriteName, string text, Color textColor)
        {
            var chip = CreatePanel(parent, name, rect);
            chip.GetComponent<Image>().color = new Color(0.012f, 0.018f, 0.024f, 0.78f);

            CreateSpriteImage(chip, "Icon",
                Anchored(0f, 0.5f, 0f, 0.5f, 18f, 0f, 24f, 24f),
                iconPath, iconSpriteName,
                new Color(textColor.r, textColor.g, textColor.b, 0.95f), true);

            var label = CreateText(chip, "Label",
                Anchored(0f, 0.5f, 1f, 0.5f, 20f, 0f, -48f, 22f),
                text, 11, FontStyles.Bold, TextAlignmentOptions.Left);
            label.color = textColor;
            label.overflowMode = TextOverflowModes.Truncate;
            return chip;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent, string name, RectSpec rect,
            string text, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            ApplyRect(rt, rect);

            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Max(10f, size - 4f);
            label.raycastTarget = false;
            return label;
        }

        public static Button CreateButton(
            Transform parent, string name, RectSpec rect,
            string labelText, Color color, string buttonSpritePath = "Assets/Gemma/Graphics/UI/Botones.png",
            string buttonSpriteName = "Botones_0")
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            ApplyRect(rt, rect);

            var image = go.GetComponent<Image>();
            var sprite = LoadSprite(buttonSpritePath, buttonSpriteName);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }
            image.color = color;
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.28f, 0.28f, 0.3f, 0.55f);
            button.colors = colors;

            var label = CreateText(go.transform, "Label", StretchFull(),
                labelText, 18, FontStyles.Bold, TextAlignmentOptions.Center);
            label.color = Color.white;
            label.overflowMode = TextOverflowModes.Truncate;
            return button;
        }

        public static Sprite LoadSprite(string path, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s &&
                    (string.IsNullOrWhiteSpace(spriteName) || s.name == spriteName))
                    return s;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
