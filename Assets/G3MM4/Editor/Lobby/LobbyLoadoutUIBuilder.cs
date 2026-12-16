using G3MM4.Editor.Shards;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Lobby.Runtime;
using G3MM4.Gameplay.Lobby.Runtime.UI;
using G3MM4.Gameplay.Shards.Data;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Builds the Lobby's "Módulos" window (shard loadout): a header button
    /// that opens a modal over the case list, the row prefab at
    /// <c>Assets/Gemma/Prefabs/Lobby/ShardLoadoutRow.prefab</c>, and the
    /// <see cref="LobbyLoadoutController"/> object. Called by
    /// <see cref="LobbySceneBuilder"/>; the modal avoids touching the
    /// existing three-panel layout.
    /// </summary>
    public static class LobbyLoadoutUIBuilder
    {
        internal const string RowPrefabPath = LobbyCaseButtonPrefabBuilder.PrefabsFolder + "/ShardLoadoutRow.prefab";

        public static LobbyLoadoutController BuildController(UnityEngine.SceneManagement.Scene scene)
        {
            ShardLoadoutSeeder.Seed();
            var go = new GameObject("LobbyLoadoutController", typeof(LobbyLoadoutController));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var so = new SerializedObject(go.GetComponent<LobbyLoadoutController>());
            so.FindProperty("_catalog").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<RuneShardCatalog>(ShardLoadoutSeeder.CatalogPath);
            so.FindProperty("_config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ShardLoadoutConfig>(ShardLoadoutSeeder.ConfigPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.GetComponent<LobbyLoadoutController>();
        }

        public static void BuildPanel(Transform canvasRoot, LobbyLoadoutController controller)
        {
            var rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
            if (rowPrefab == null) rowPrefab = BuildRowPrefab();

            // Sits inside the right end of the header band, centred on it.
            var openButton = LobbyStyle.SpriteButton(canvasRoot, "ModulesButton",
                Room404UIFactory.Anchored(1f, 1f, 1f, 1f, -(LobbyStyle.Edge + 150f),
                    -(LobbyStyle.Edge + LobbyStyle.HeaderHeight / 2f), 220f, 62f),
                "MÓDULOS", LobbyStyle.PurpleButton, 20f);

            var window = Room404UIFactory.CreatePanel(canvasRoot, "LoadoutWindow", Room404UIFactory.StretchFull());
            var dim = window.GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.85f);
            dim.raycastTarget = true;   // blocks clicks on the lobby behind the modal

            // 90% of the screen height: phones in landscape are short. The purple frame's fill is opaque: at 0.97 alpha the Lobby text behind read through.
            var body = LobbyStyle.Frame(window, "Body",
                Room404UIFactory.Anchored(0.5f, 0.05f, 0.5f, 0.95f, 0f, 0f, 960f, 0f), LobbyStyle.PurpleFrame);

            Text(body, "Title", Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, -66f, -140f, 44f),
                "MÓDULOS DE LENGUAJE", 26, FontStyles.Bold, TextAlignmentOptions.Center, LobbyStyle.Gold);
            LobbyStyle.Display(body.Find("Title").GetComponent<TextMeshProUGUI>());
            var ram = Text(body, "RamLabel", Room404UIFactory.Anchored(0f, 1f, 0.5f, 1f, 50f, -118f, -100f, 32f),
                "RAM: 0/6", 21, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.7f, 0.85f, 1f, 1f));
            var synergy = Text(body, "SynergyLabel", Room404UIFactory.Anchored(0.5f, 1f, 1f, 1f, -50f, -118f, -100f, 32f),
                "Sin sinergias activas.", 17, FontStyles.Italic, TextAlignmentOptions.Right, new Color(0.6f, 0.95f, 0.7f, 1f));

            // Scrollable list: a viewport clips a content grid that grows with the rows.
            var viewport = Room404UIFactory.CreatePanel(body, "ShardList",
                Room404UIFactory.StretchWithPadding(60f, 175f, 60f, 150f));
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var list = Room404UIFactory.CreatePanel(viewport, "Content",
                Room404UIFactory.Anchored(0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f));
            list.pivot = new Vector2(0.5f, 1f);
            list.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var layout = list.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(400f, 70f);
            layout.spacing = new Vector2(20f, 10f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.GetComponent<Image>().raycastTarget = true;   // lets the wheel and drag reach the ScrollRect

            var empty = Text(viewport, "EmptyLabel", Room404UIFactory.StretchFull(),
                "Todavía no hay módulos. Descubre palabras en los casos para instalarlas aquí.",
                19, FontStyles.Italic, TextAlignmentOptions.Center, new Color(0.75f, 0.78f, 0.86f, 1f));

            var feedback = Text(body, "FeedbackLabel", Room404UIFactory.Anchored(0f, 0f, 1f, 0f, 0f, 150f, -140f, 30f),
                "", 17, FontStyles.Normal, TextAlignmentOptions.Center, new Color(1f, 0.55f, 0.45f, 1f));

            var clear = LobbyStyle.SpriteButton(body, "ClearButton",
                Room404UIFactory.Anchored(0.5f, 0f, 0.5f, 0f, -150f, 95f, 260f, 62f),
                "QUITAR TODO", LobbyStyle.CyanButton);
            var close = LobbyStyle.SpriteButton(body, "CloseButton",
                Room404UIFactory.Anchored(0.5f, 0f, 0.5f, 0f, 150f, 95f, 260f, 62f),
                "LISTO", LobbyStyle.GoldButton);

            var panel = canvasRoot.gameObject.AddComponent<LobbyLoadoutPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_loadoutController").objectReferenceValue = controller;
            so.FindProperty("_window").objectReferenceValue = window.gameObject;
            so.FindProperty("_openButton").objectReferenceValue = openButton;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_clearButton").objectReferenceValue = clear;
            so.FindProperty("_rowContainer").objectReferenceValue = list;
            so.FindProperty("_rowPrefab").objectReferenceValue = rowPrefab.GetComponent<ShardLoadoutRow>();
            so.FindProperty("_emptyLabel").objectReferenceValue = empty;
            so.FindProperty("_ramLabel").objectReferenceValue = ram;
            so.FindProperty("_synergyLabel").objectReferenceValue = synergy;
            so.FindProperty("_feedbackLabel").objectReferenceValue = feedback;
            so.ApplyModifiedPropertiesWithoutUndo();

            window.gameObject.SetActive(false);
        }

        [MenuItem("G3MM4/UI/Build Shard Loadout Row Prefab")]
        public static GameObject BuildRowPrefab()
        {
            EnsurePrefabFolder();

            var root = new GameObject("ShardLoadoutRow", typeof(RectTransform), typeof(Image), typeof(ShardLoadoutRow));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(410f, 70f);
            root.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.11f, 0.9f);

            var highlight = Room404UIFactory.CreatePanel(root.transform, "EquippedHighlight", Room404UIFactory.StretchFull());
            highlight.GetComponent<Image>().color = new Color(0.3f, 0.75f, 1f, 0.25f);

            var word = Text(root.transform, "WordLabel", Room404UIFactory.Anchored(0f, 0.5f, 1f, 1f, 16f, 0f, -150f, 0f),
                "WORD", 18, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.95f, 0.96f, 1f, 1f));
            var detail = Text(root.transform, "DetailLabel", Room404UIFactory.Anchored(0f, 0f, 1f, 0.5f, 16f, 0f, -150f, 0f),
                "Común · 1 RAM", 12, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.7f, 0.75f, 0.85f, 1f));
            var action = Room404UIFactory.CreateButton(root.transform, "ActionButton",
                Room404UIFactory.Anchored(1f, 0.5f, 1f, 0.5f, -68f, 0f, 120f, 46f),
                "Instalar", new Color(0.2f, 0.45f, 0.7f, 1f));

            var so = new SerializedObject(root.GetComponent<ShardLoadoutRow>());
            so.FindProperty("_wordLabel").objectReferenceValue = word;
            so.FindProperty("_detailLabel").objectReferenceValue = detail;
            so.FindProperty("_actionButton").objectReferenceValue = action;
            so.FindProperty("_actionLabel").objectReferenceValue = action.GetComponentInChildren<TextMeshProUGUI>(true);
            so.FindProperty("_equippedHighlight").objectReferenceValue = highlight.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static void EnsurePrefabFolder()
        {
            if (AssetDatabase.IsValidFolder(LobbyCaseButtonPrefabBuilder.PrefabsFolder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Gemma/Prefabs", "Lobby");
        }

        private static TextMeshProUGUI Text(Transform parent, string name, Room404UIFactory.RectSpec rect,
            string text, float size, FontStyles style, TextAlignmentOptions align, Color color)
        {
            var label = Room404UIFactory.CreateText(parent, name, rect, text, size, style, align);
            label.color = color;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }
    }
}
