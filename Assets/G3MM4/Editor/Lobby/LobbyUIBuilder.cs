using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Lobby.Runtime.UI;
using G3MM4.Gameplay.Shared.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Builds the visual tree of the Lobby scene and returns the references
    /// <see cref="LobbySceneBuilder"/> wires into <see cref="LobbyUI"/>.
    /// Layout: the grid in <see cref="LobbyStyle"/> (header band, cases |
    /// case file | stats columns, difficulty band at the bottom).
    /// </summary>
    public static class LobbyUIBuilder
    {
        public sealed class Result
        {
            public RectTransform CaseListContainer;
            public LobbyCaseFileView CaseFile;
            public Button EnterButton;
            public LobbyStatsPanel StatsPanel;
            public TextMeshProUGUI MariusLine;
        }

        private const string GlowSprite = "Assets/Gemma/Graphics/UI/Generated/SoftGlow.png";

        public static Result Build(Transform canvasRoot)
        {
            var result = new Result();
            BuildBackground(canvasRoot);
            result.MariusLine = BuildHeader(canvasRoot);
            BuildLeftPanel(canvasRoot, result);
            result.CaseFile = LobbyCaseFileBuilder.Build(canvasRoot, out result.EnterButton);
            result.StatsPanel = BuildRightPanel(canvasRoot);
            BuildMotes(canvasRoot);
            return result;
        }

        private static void BuildBackground(Transform root)
        {
            var bg = Room404UIFactory.CreateSpritePanel(root, "Background", Room404UIFactory.StretchFull(),
                LobbyStyle.BackgroundArt, null, Color.white, Image.Type.Simple);
            // Cropped to fill, never stretched: the screen may be anything from 4:3 to 21:9.
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1344f / 768f;
            // Darkens the painting so the framed panels read first.
            var shade = Room404UIFactory.CreatePanel(root, "BackgroundShade", Room404UIFactory.StretchFull());
            shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        }

        private static TextMeshProUGUI BuildHeader(Transform root)
        {
            var header = LobbyStyle.Frame(root, "Header", LobbyStyle.HeaderRect(), LobbyStyle.Banner);

            var title = Room404UIFactory.CreateText(header, "Title",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, -125f, 17f, -390f, 54f),
                "CÁMARA DE MEMORIA", 36, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = LobbyStyle.Gold;
            title.characterSpacing = 4f;
            LobbyStyle.Display(title);

            // Filled at runtime by MariusGreeting, typed out letter by letter.
            var line = Room404UIFactory.CreateText(header, "MariusLine",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, -125f, -27f, -390f, 30f),
                "", 19, FontStyles.Italic, TextAlignmentOptions.Left);
            line.color = LobbyStyle.BodyText;
            return line;
        }

        private static void BuildLeftPanel(Transform root, Result r)
        {
            var panel = LobbyStyle.Frame(root, "CaseListPanel", LobbyStyle.LeftColumn(), LobbyStyle.CyanFrame);
            LobbyStyle.ColumnHeader(panel, "CASOS", LobbyStyle.Cyan);
            r.CaseListContainer = BuildVerticalScroll(panel, "CaseList");
        }

        private static LobbyStatsPanel BuildRightPanel(Transform root)
        {
            var panel = LobbyStyle.Frame(root, "StatsPanel", LobbyStyle.RightColumn(), LobbyStyle.PurpleFrame);
            LobbyStyle.ColumnHeader(panel, "CRISTAL DE MEMORIA", LobbyStyle.Violet);

            var stats = panel.gameObject.AddComponent<LobbyStatsPanel>();
            var so = new SerializedObject(stats);
            so.FindProperty("_casesCompletedLabel").objectReferenceValue = MakeStatLabel(panel, "CasesCleared", 0);
            so.FindProperty("_shardsCountLabel").objectReferenceValue    = MakeStatLabel(panel, "Vocabulary", 1);
            so.FindProperty("_interrogationsLabel").objectReferenceValue = MakeStatLabel(panel, "Interrogations", 2);
            so.FindProperty("_translationsLabel").objectReferenceValue   = MakeStatLabel(panel, "Translations", 3);
            so.FindProperty("_lastActiveLabel").objectReferenceValue     = MakeStatLabel(panel, "LastActive", 4);
            so.FindProperty("_vocabularyBar").objectReferenceValue       = MakeVocabularyBar(panel);
            so.ApplyModifiedPropertiesWithoutUndo();
            return stats;
        }

        // Thin bar right under the "Vocabulario" row.
        private static Image MakeVocabularyBar(Transform panel)
        {
            var track = Room404UIFactory.CreatePanel(panel, "VocabularyTrack",
                Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -224f, -2f * LobbyStyle.FramePadding, 8f));
            track.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            var fill = Room404UIFactory.CreatePanel(track, "Fill", Room404UIFactory.StretchFull()).GetComponent<Image>();
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            fill.color = LobbyStyle.Gold;
            return fill;
        }

        // Above the panels (they are opaque) but faint and below the footer and the modal.
        private static void BuildMotes(Transform root)
        {
            var layer = Room404UIFactory.CreatePanel(root, "AmbientMotes", Room404UIFactory.StretchFull());
            layer.GetComponent<Image>().enabled = false;
            var motes = layer.gameObject.AddComponent<UIAmbientMotes>();
            var so = new SerializedObject(motes);
            so.FindProperty("_sprite").objectReferenceValue = Room404UIFactory.LoadSprite(GlowSprite, null);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI MakeStatLabel(Transform parent, string name, int index)
        {
            float y = -128f - index * 64f;
            var label = Room404UIFactory.CreateText(parent, name,
                Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, y, -2f * LobbyStyle.FramePadding, 40f),
                "—", 21, FontStyles.Normal, TextAlignmentOptions.Left);
            label.color = LobbyStyle.BodyText;
            return label;
        }

        private static RectTransform BuildVerticalScroll(Transform parent, string name)
        {
            // Top-anchored so the ContentSizeFitter grows the list downwards from under the header.
            var container = Room404UIFactory.CreatePanel(parent, name,
                Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, 0f, -2f * (LobbyStyle.FramePadding - 20f), 0f));
            container.pivot = new Vector2(0.5f, 1f);
            container.anchoredPosition = new Vector2(0f, -96f);
            container.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            var layout = container.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(4, 4, 4, 4);

            var fitter = container.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return container;
        }
    }
}
