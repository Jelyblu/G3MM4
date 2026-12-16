using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Lobby.Runtime.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Builds the interrogation difficulty selector on the Lobby Canvas.
    /// Called by <see cref="LobbySceneBuilder"/> and, for scenes built before
    /// it existed, from a safe menu that adds it to the open Lobby scene.
    /// </summary>
    public static class LobbyDifficultyUIBuilder
    {
        public const string PanelName = "DifficultyPanel";

        [MenuItem("G3MM4/UI/Add Lobby Difficulty Selector (safe)")]
        public static void AddToOpenLobby()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                Debug.LogError("[LobbyDifficultyUIBuilder] Save or discard the open scene first.");
                return;
            }
            var lobbyUi = Object.FindFirstObjectByType<LobbyUI>(FindObjectsInactive.Include);
            if (lobbyUi == null)
            {
                Debug.LogError("[LobbyDifficultyUIBuilder] Open the Lobby scene first: no LobbyUI found.");
                return;
            }
            var canvas = lobbyUi.GetComponentInParent<Canvas>(true);
            // Rebuilding only replaces this builder's own panel, so re-running restyles it.
            var old = canvas.transform.Find(PanelName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Build(canvas.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static DifficultySelector Build(Transform canvasRoot)
        {
            // Footer band of the Lobby grid: explanation on the left, the three choices on the right.
            var panel = LobbyStyle.Frame(canvasRoot, PanelName, LobbyStyle.FooterRect(), LobbyStyle.Banner);

            var header = Room404UIFactory.CreateText(panel, "Header",
                Room404UIFactory.Anchored(0f, 0.5f, 0.55f, 0.5f, 35f, 16f, -70f, 32f),
                "AYUDA EN INTERROGATORIOS", 22, FontStyles.Bold, TextAlignmentOptions.Left);
            header.color = LobbyStyle.Gold;
            header.characterSpacing = 6f;

            var description = Room404UIFactory.CreateText(panel, "Description",
                Room404UIFactory.Anchored(0f, 0.5f, 0.55f, 0.5f, 35f, -20f, -70f, 28f),
                "", 19, FontStyles.Italic, TextAlignmentOptions.Left);
            description.color = LobbyStyle.BodyText;

            var easy = MakeButton(panel, "EasyButton", "FÁCIL", -540f);
            var medium = MakeButton(panel, "MediumButton", "MEDIO", -310f);
            var hard = MakeButton(panel, "HardButton", "DIFÍCIL", -80f);

            var selector = panel.gameObject.AddComponent<DifficultySelector>();
            var so = new SerializedObject(selector);
            so.FindProperty("_easyButton").objectReferenceValue = easy;
            so.FindProperty("_mediumButton").objectReferenceValue = medium;
            so.FindProperty("_hardButton").objectReferenceValue = hard;
            so.FindProperty("_descriptionLabel").objectReferenceValue = description;
            so.FindProperty("_selectedSprite").objectReferenceValue = Room404UIFactory.LoadSprite(LobbyStyle.ButtonsSheet, LobbyStyle.GoldButton);
            so.FindProperty("_idleSprite").objectReferenceValue = Room404UIFactory.LoadSprite(LobbyStyle.ButtonsSheet, LobbyStyle.CyanButton);
            so.ApplyModifiedPropertiesWithoutUndo();
            return selector;
        }

        private static Button MakeButton(RectTransform panel, string name, string label, float x)
        {
            // x is the button's right edge measured from the band's right edge.
            return LobbyStyle.SpriteButton(panel, name,
                Room404UIFactory.Anchored(1f, 0.5f, 1f, 0.5f, x - 105f, 0f, 210f, 62f),
                label, LobbyStyle.CyanButton, 20f);
        }
    }
}
