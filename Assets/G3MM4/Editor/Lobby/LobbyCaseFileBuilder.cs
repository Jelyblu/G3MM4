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
    /// Builds the Lobby's centre column (the case file) and its <see cref="LobbyCaseFileView"/>.
    /// Top to bottom: header, cover (top 42%), title, briefing, status, enter button.
    /// Only the cover and the briefing change size with the screen.
    /// </summary>
    public static class LobbyCaseFileBuilder
    {
        private const float CoverTop = 96f;
        private const float CoverFromY = 0.58f;
        private const float BriefingBottom = 152f;

        public static LobbyCaseFileView Build(Transform root, out Button enterButton)
        {
            var panel = LobbyStyle.Frame(root, "BriefingPanel", LobbyStyle.CenterColumn(), LobbyStyle.GoldFrame);
            LobbyStyle.ColumnHeader(panel, "EXPEDIENTE", LobbyStyle.Gold);
            const float pad = LobbyStyle.FramePadding;

            var cover = BuildCover(panel, out var lockedMark);

            var title = Room404UIFactory.CreateText(panel, "Title", new Room404UIFactory.RectSpec(
                new Vector2(0f, CoverFromY), new Vector2(1f, CoverFromY), new Vector2(0f, -32f), new Vector2(-2f * pad, 48f)),
                "Case Title", 30, FontStyles.Bold, TextAlignmentOptions.Center);
            title.color = Color.white;
            LobbyStyle.Display(title);

            var briefing = Room404UIFactory.CreateText(panel, "Briefing", new Room404UIFactory.RectSpec(
                new Vector2(0f, 0f), new Vector2(1f, CoverFromY),
                new Vector2(0f, (BriefingBottom - 62f) / 2f), new Vector2(-2f * (pad + 10f), -(BriefingBottom + 62f))),
                "Briefing goes here.", 22, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            briefing.color = LobbyStyle.BodyText;
            briefing.textWrappingMode = TextWrappingModes.Normal;
            briefing.fontSizeMin = 17f;
            briefing.lineSpacing = 6f;
            briefing.overflowMode = TextOverflowModes.Ellipsis;

            var status = Room404UIFactory.CreateText(panel, "Status",
                Room404UIFactory.Anchored(0f, 0f, 1f, 0f, 0f, 132f, -2f * pad, 30f),
                "LISTO.", 17, FontStyles.Italic, TextAlignmentOptions.Center);
            status.color = LobbyStyle.Cyan;

            enterButton = LobbyStyle.SpriteButton(panel, "EnterButton",
                Room404UIFactory.Anchored(0.5f, 0f, 0.5f, 0f, 0f, 78f, 300f, 64f),
                "ENTRAR", LobbyStyle.GoldButton, 22f);

            var view = panel.gameObject.AddComponent<LobbyCaseFileView>();
            var so = new SerializedObject(view);
            so.FindProperty("_cover").objectReferenceValue = cover;
            so.FindProperty("_lockedMark").objectReferenceValue = lockedMark;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_briefing").objectReferenceValue = briefing;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_enterButton").objectReferenceValue = enterButton;
            so.FindProperty("_enterLabel").objectReferenceValue = enterButton.GetComponentInChildren<TextMeshProUGUI>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // The cover is cropped (Envelope) inside a mask, never stretched, and drifts slowly.
        private static Image BuildCover(Transform panel, out GameObject lockedMark)
        {
            var mask = Room404UIFactory.CreatePanel(panel, "CoverMask", new Room404UIFactory.RectSpec(
                new Vector2(0f, CoverFromY), Vector2.one, new Vector2(0f, -CoverTop / 2f), new Vector2(-80f, -CoverTop)));
            mask.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            mask.gameObject.AddComponent<RectMask2D>();

            var cover = Room404UIFactory.CreatePanel(mask, "Cover", Room404UIFactory.StretchFull()).GetComponent<Image>();
            var fit = cover.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1536f / 448f;
            cover.gameObject.AddComponent<UIKenBurns>();
            cover.enabled = false;   // LobbyCaseFileView turns it on when the case has art

            lockedMark = Room404UIFactory.CreateSpriteImage(mask, "LockedMark",
                Room404UIFactory.Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 110f, 110f),
                LobbyCaseButtonPrefabBuilder.IconSheet, LobbyCaseButtonPrefabBuilder.LockedIconName, Color.white, true).gameObject;
            lockedMark.SetActive(false);
            return cover;
        }
    }
}
