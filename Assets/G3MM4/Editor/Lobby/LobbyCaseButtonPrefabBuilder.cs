using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Lobby.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Builds and saves a <see cref="CaseSelectionButton"/> prefab at
    /// <c>Assets/Gemma/Prefabs/Lobby/CaseSelectionButton.prefab</c>. The
    /// prefab is a Button with a title label, status label, lock icon,
    /// completed icon, and selected highlight — all wired to the
    /// <see cref="CaseSelectionButton"/> serialized fields.
    /// </summary>
    public static class LobbyCaseButtonPrefabBuilder
    {
        internal const string PrefabsFolder = "Assets/Gemma/Prefabs/Lobby";
        // The game's icon sheet: cyan "?" for a locked case, gold scales for a closed one.
        public const string IconSheet = "Assets/Gemma/Graphics/UI/Iconos.png";
        public const string LockedIconName = "Iconos_12";
        public const string CompletedIconName = "Iconos_6";
        private const string PlateSheet = "Assets/Gemma/Graphics/UI/ContenedorLargo0.png";
        private const string PlateSprite = "ContenedorLargo0_0";
        public const string PrefabPath = PrefabsFolder + "/CaseSelectionButton.prefab";

        public static GameObject BuildAndSave()
        {
            EnsureFolder();

            var root = new GameObject("CaseSelectionButton",
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(CaseSelectionButton));
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(400f, 128f);
            // Same plate as the rest of the game's bars, so a case reads as a framed card.
            var plate = root.GetComponent<Image>();
            plate.sprite = Room404UIFactory.LoadSprite(PlateSheet, PlateSprite);
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 1.6f;

            // The selected case wears the gold frame instead of a flat colour block.
            var highlight = Room404UIFactory.CreateSpritePanel(root.transform, "SelectedHighlight",
                Room404UIFactory.StretchFull(), LobbyStyle.FramesSheet, LobbyStyle.GoldFrame,
                new Color(1f, 1f, 1f, 0.9f), Image.Type.Sliced);
            highlight.GetComponent<Image>().pixelsPerUnitMultiplier = 3f;
            highlight.gameObject.SetActive(false);

            var lockIcon = Room404UIFactory.CreateSpriteImage(root.transform, "LockIcon",
                Room404UIFactory.Anchored(0f, 0.5f, 0f, 0.5f, 56f, 0f, 34f, 34f),
                IconSheet, LockedIconName, Color.white, true);
            lockIcon.gameObject.SetActive(false);

            var completedIcon = Room404UIFactory.CreateSpriteImage(root.transform, "CompletedIcon",
                Room404UIFactory.Anchored(1f, 0.5f, 1f, 0.5f, -56f, 0f, 34f, 34f),
                IconSheet, CompletedIconName, Color.white, true);
            completedIcon.gameObject.SetActive(false);

            var titleLabel = Room404UIFactory.CreateText(root.transform, "TitleLabel",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, 9f, 13f, -170f, 30f),
                "Case Title", 22, FontStyles.Bold, TextAlignmentOptions.Left);
            titleLabel.color = new Color(0.95f, 0.96f, 1f, 1f);

            var statusLabel = Room404UIFactory.CreateText(root.transform, "StatusLabel",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, 9f, -19f, -170f, 22f),
                "READY", 17, FontStyles.Normal, TextAlignmentOptions.Left);
            statusLabel.color = new Color(0.7f, 0.75f, 0.85f, 1f);
            // One line per field: a wrapped title pushed the status out of the card.
            titleLabel.textWrappingMode = TextWrappingModes.NoWrap;
            statusLabel.textWrappingMode = TextWrappingModes.NoWrap;

            LobbyStyle.ApplyBodyFonts(root.transform);
            LobbyStyle.Juice(root);

            WireSerializedFields(root, titleLabel, statusLabel, lockIcon.gameObject, completedIcon.gameObject, highlight.gameObject);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static void WireSerializedFields(GameObject root,
            TMP_Text titleLabel, TMP_Text statusLabel,
            GameObject lockIcon, GameObject completedIcon, GameObject selectedHighlight)
        {
            var button = root.GetComponent<CaseSelectionButton>();
            var so = new SerializedObject(button);
            so.FindProperty("_titleLabel").objectReferenceValue = titleLabel;
            so.FindProperty("_statusLabel").objectReferenceValue = statusLabel;
            so.FindProperty("_lockIcon").objectReferenceValue = lockIcon.GetComponent<Image>();
            so.FindProperty("_completedIcon").objectReferenceValue = completedIcon.GetComponent<Image>();
            so.FindProperty("_selectedHighlight").objectReferenceValue = selectedHighlight.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(PrefabsFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Gemma/Prefabs", "Lobby");
        }
    }
}
