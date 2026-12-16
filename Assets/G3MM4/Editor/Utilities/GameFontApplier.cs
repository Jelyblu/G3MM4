using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Moves every UI label still on the TMP default font (LiberationSans) to the game's
    /// typefaces: Cinzel for titles, headers and short button labels; Rajdhani for anything
    /// that is read (sentences, words on tiles, dialogue). Labels already on a game font are left alone,
    /// so re-running is safe. Prefab assets are edited in place; in scenes only scene-owned
    /// labels are touched, prefab instances inherit from their asset.
    /// </summary>
    public static class GameFontApplier
    {
        private static readonly string[] Prefabs =
        {
            "Assets/Gemma/Prefabs/PrototypeUI/TranslationUI.prefab",
            "Assets/Gemma/Prefabs/PrototypeUI/InterrogationUI.prefab",
            "Assets/Gemma/Prefabs/System/InterrogationUI.prefab",
            "Assets/Gemma/Prefabs/UI/TranslationUI.prefab",
            "Assets/Gemma/Prefabs/UI/CaseInterestInspectionUI.prefab",
            "Assets/Gemma/Prefabs/UI/HelpTokenTile.prefab",
            "Assets/Gemma/Prefabs/UI/ChatBubble.prefab",
            "Assets/Gemma/Prefabs/UI/WordTile.prefab",
            "Assets/Gemma/Prefabs/Lobby/ShardLoadoutRow.prefab",
        };

        private static readonly string[] Scenes =
        {
            "Assets/Gemma/Scenes/Test/Case01Test.unity",
            "Assets/Gemma/Scenes/Test/Case01Room404.unity",
            "Assets/Gemma/Scenes/Test/Case02Test.unity",
            "Assets/Gemma/Scenes/Test/InterrogationTest.unity",
            "Assets/Gemma/Scenes/Test/TranslationTest.unity",
        };

        [MenuItem("G3MM4/UI/Apply Game Fonts To UI (safe)")]
        public static void ApplyAll()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError("[GameFontApplier] Save or discard the open scenes first.");
                    return;
                }

            string returnTo = EditorSceneManager.GetActiveScene().path;
            int changed = 0;
            foreach (var path in Prefabs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = ApplyTo(root, false);
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                changed += n;
            }
            foreach (var path in Scenes)
            {
                if (!System.IO.File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = 0;
                foreach (var go in scene.GetRootGameObjects()) n += ApplyTo(go, true);
                if (n > 0) EditorSceneManager.SaveScene(scene);
                changed += n;
            }
            if (!string.IsNullOrEmpty(returnTo)) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);
            Debug.Log($"[GameFontApplier] {changed} labels moved to the game fonts.");
        }

        public static int ApplyTo(GameObject root, bool skipPrefabInstances)
        {
            var display = GameFonts.Load(GameFonts.Display);
            var body = GameFonts.Load(GameFonts.Body);
            var bold = GameFonts.Load(GameFonts.BodyBold);
            int count = 0;
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.font != null && !label.font.name.StartsWith("LiberationSans")) continue;
                if (skipPrefabInstances && PrefabUtility.IsPartOfPrefabInstance(label)
                    && !PrefabUtility.IsAddedGameObjectOverride(label.gameObject)) continue;

                bool isBold = (label.fontStyle & FontStyles.Bold) != 0;
                bool isDisplay = IsDisplay(label, isBold);
                label.font = isDisplay ? display : isBold ? bold : body;
                label.fontStyle &= ~FontStyles.Bold;
                // Rajdhani is condensed and needs ~15% more size to read the same; Cinzel runs wide.
                float scale = isDisplay ? 0.92f : 1.15f;
                label.fontSize *= scale;
                label.fontSizeMax *= scale;
                label.fontSizeMin *= scale;
                if (IsOnTile(label)) FitOnOneLine(label);
                EditorUtility.SetDirty(label);
                count++;
            }
            return count;
        }

        // A word on a tile must never break mid-word ("negotiat/e"): it shrinks instead.
        public static void FitOnOneLine(TMP_Text label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            // Cap at the designed size: TMP's default max (72) would grow short words to fill the tile.
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Min(10f, label.fontSize);
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static bool IsOnTile(TMP_Text label)
        {
            for (var t = label.transform; t != null; t = t.parent)
                if (t.name.Contains("Tile")) return true;
            return false;
        }

        private static bool IsDisplay(TMP_Text label, bool isBold)
        {
            for (var t = label.transform; t != null; t = t.parent)
                if (t.name.Contains("Tile") || t.name.Contains("Phrase") || t.name.Contains("Bubble")) return false;

            string name = label.name;
            if (name.Contains("Title") || name.Contains("Header") || name.Contains("Heading")) return true;
            // Short fixed labels on buttons (SEND, DECODE...) are display; sentences filled at runtime are not.
            bool onButton = label.GetComponentInParent<Button>(true) != null;
            string text = label.text ?? "";
            if (onButton && text.Length > 0 && text.Length <= 16) return true;
            return isBold && label.fontSize >= 26f;
        }
    }
}
