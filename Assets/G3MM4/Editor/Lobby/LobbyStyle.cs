using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Shared.Runtime.UI;
using UnityEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// One layout grid and one set of frames for every Lobby builder, so the
    /// header, the three columns and the difficulty bar share edges instead of
    /// each builder guessing its own offsets (canvas reference 1920x1080).
    /// </summary>
    public static class LobbyStyle
    {
        public const string BackgroundArt = "Assets/Gemma/Graphics/Scenarios/LobbyMariusOffice.png";
        public const string FramesSheet = "Assets/Gemma/Graphics/UI/ContenedoresDeColores.png";
        public const string BannerSheet = "Assets/Gemma/Graphics/UI/ContenedorLargo1.png";
        public const string ButtonsSheet = "Assets/Gemma/Graphics/UI/Botones.png";
        public const string ClickClip = "Assets/Gemma/Audio/SFX/audio-pop-de-cerrar-boton-cyberpunk-medieval-nimona-.mp3";
        public const string MusicClip = "Assets/Gemma/Audio/Music/Above_The_Rain.mp3";

        public const string CyanFrame = "ContenedoresDeColores_0";
        public const string GoldFrame = "ContenedoresDeColores_1";
        public const string PurpleFrame = "ContenedoresDeColores_2";
        public const string Banner = "ContenedorLargo1_0";
        public const string CyanButton = "Botones_0";
        public const string GoldButton = "Botones_1";
        public const string PurpleButton = "Botones_2";

        // Grid: outer edge, gap between blocks, header and footer bands.
        public const float Edge = 40f;
        public const float Gutter = 20f;
        public const float HeaderHeight = 136f;
        public const float FooterHeight = 120f;
        public const float ColumnTop = Edge + HeaderHeight + Gutter;
        public const float ColumnBottom = Edge + FooterHeight + Gutter;
        // Columns split the width by share, not pixels: the canvas scales by height (match = 1),
        // so a wider phone gets a wider case file instead of a squashed screen.
        public const float CasesShare = 0.28f;
        public const float StatsShare = 0.24f;
        // Inner padding of a framed panel: keeps text clear of the 9-slice ornaments.
        public const float FramePadding = 56f;
        public const float ColumnHeaderY = -58f;

        // The frame sheets are ~110 px of ornament per side; halving keeps them in scale with the buttons.
        private const float FrameScale = 2f;
        private const float BannerScale = 1.4f;
        private const float ButtonScale = 4.5f;

        public static readonly Color Gold = new Color(1f, 0.78f, 0.36f, 1f);
        public static readonly Color Cyan = new Color(0.45f, 0.9f, 1f, 1f);
        public static readonly Color Violet = new Color(0.82f, 0.62f, 1f, 1f);
        public static readonly Color BodyText = new Color(0.9f, 0.91f, 0.96f, 1f);
        public static readonly Color MutedText = new Color(0.72f, 0.76f, 0.86f, 1f);

        public static Room404UIFactory.RectSpec HeaderRect() =>
            Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -(Edge + HeaderHeight / 2f), -2f * Edge, HeaderHeight);

        public static Room404UIFactory.RectSpec FooterRect() =>
            Room404UIFactory.Anchored(0f, 0f, 1f, 0f, 0f, Edge + FooterHeight / 2f, -2f * Edge, FooterHeight);

        public static Room404UIFactory.RectSpec LeftColumn() => Column(0f, CasesShare, Edge, Gutter / 2f);
        public static Room404UIFactory.RectSpec CenterColumn() => Column(CasesShare, 1f - StatsShare, Gutter / 2f, Gutter / 2f);
        public static Room404UIFactory.RectSpec RightColumn() => Column(1f - StatsShare, 1f, Gutter / 2f, Edge);

        private static Room404UIFactory.RectSpec Column(float fromX, float toX, float left, float right) =>
            new Room404UIFactory.RectSpec(new Vector2(fromX, 0f), new Vector2(toX, 1f),
                new Vector2((left - right) / 2f, (ColumnBottom - ColumnTop) / 2f),
                new Vector2(-(left + right), -(ColumnTop + ColumnBottom)));

        public static RectTransform Frame(Transform parent, string name, Room404UIFactory.RectSpec rect, string sprite)
        {
            var sheet = sprite == Banner ? BannerSheet : FramesSheet;
            var panel = Room404UIFactory.CreateSpritePanel(parent, name, rect, sheet, sprite, Color.white, Image.Type.Sliced);
            panel.GetComponent<Image>().pixelsPerUnitMultiplier = sprite == Banner ? BannerScale : FrameScale;
            if (sprite != Banner)
            {
                // The frames' own fill is saturated (teal, brown, purple): a dark inner plate keeps
                // the coloured ornaments and lets the text read.
                var shade = Room404UIFactory.CreatePanel(panel, "Shade", Room404UIFactory.StretchWithPadding(24f, 24f, 24f, 24f));
                shade.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.62f);
            }
            return panel;
        }

        public static TextMeshProUGUI ColumnHeader(Transform panel, string text, Color color)
        {
            var label = Room404UIFactory.CreateText(panel, "Header",
                Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, ColumnHeaderY, -2f * FramePadding, 36f),
                text, 22, FontStyles.Bold, TextAlignmentOptions.Center);
            label.color = color;
            label.characterSpacing = 4f;
            return Display(label);
        }

        public static Button SpriteButton(Transform parent, string name, Room404UIFactory.RectSpec rect,
            string label, string sprite, float fontSize = 20f)
        {
            var button = Room404UIFactory.CreateButton(parent, name, rect, label, Color.white, ButtonsSheet, sprite);
            button.GetComponent<Image>().pixelsPerUnitMultiplier = ButtonScale;
            var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.characterSpacing = 2f;
            Display(text);
            Juice(button.gameObject);
            return button;
        }

        /// <summary>Hover/press scale and the game's click sound, for any Lobby control.</summary>
        public static void Juice(GameObject control)
        {
            if (control.GetComponent<UIHoverScale>() == null) control.AddComponent<UIHoverScale>();
            if (control.GetComponent<Button>() == null || control.GetComponent<ButtonClickAudio>() != null) return;
            var audio = control.AddComponent<ButtonClickAudio>();
            var so = new SerializedObject(audio);
            so.FindProperty("_button").objectReferenceValue = control.GetComponent<Button>();
            so.FindProperty("_clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClip);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Cinzel: titles, column headers and button labels.</summary>
        public static TextMeshProUGUI Display(TextMeshProUGUI label)
        {
            label.font = GameFonts.Load(GameFonts.Display);
            label.fontStyle &= ~FontStyles.Bold;
            return label;
        }

        /// <summary>
        /// Every label still on the TMP default font gets Rajdhani. Rajdhani is condensed,
        /// so sizes grow 15% to keep the same reading size as LiberationSans.
        /// </summary>
        public static void ApplyBodyFonts(Transform root)
        {
            var body = GameFonts.Load(GameFonts.Body);
            var bold = GameFonts.Load(GameFonts.BodyBold);
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.font != null && !label.font.name.StartsWith("LiberationSans")) continue;
                bool isBold = (label.fontStyle & FontStyles.Bold) != 0;
                label.font = isBold ? bold : body;
                label.fontStyle &= ~FontStyles.Bold;
                label.fontSize *= 1.15f;
                label.fontSizeMax *= 1.15f;
                label.fontSizeMin *= 1.15f;
            }
        }
    }
}
