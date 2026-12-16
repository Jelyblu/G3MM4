using G3MM4.Editor.Lobby;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Shared.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace G3MM4.Editor.Case01
{
    /// <summary>
    /// The case's screen frame: where G3MM4 is and what the case asks for next, in the
    /// Lobby's banner style, plus the Lobby's drifting motes. It sits under every other
    /// canvas and has no raycaster, so it never steals a click from the world or a panel.
    /// </summary>
    public static class Case01HotelHudBuilder
    {
        private const string HudName = "CaseHUD";
        private const string GlowSprite = "Assets/Gemma/Graphics/UI/Generated/SoftGlow.png";

        public static void Build(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == HudName) Object.DestroyImmediate(go);

            var canvasGo = new GameObject(HudName, typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var root = canvasGo.transform;

            BuildMotes(root);
            BuildLocationBanner(root);
        }

        private static void BuildLocationBanner(Transform root)
        {
            var banner = LobbyStyle.Frame(root, "LocationBanner",
                Room404UIFactory.Anchored(0f, 1f, 0f, 1f, 40f + 380f, -40f - 68f, 760f, 136f), LobbyStyle.Banner);
            banner.GetComponent<Image>().raycastTarget = false;

            var place = Room404UIFactory.CreateText(banner, "PlaceName",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, 0f, 17f, -100f, 54f),
                "HOTEL NEON LOTUS <size=60%><color=#B79BFF>· VESTÍBULO</color></size>", 34,
                FontStyles.Normal, TextAlignmentOptions.Left);
            LobbyStyle.Display(place).color = LobbyStyle.Gold;

            var objective = Room404UIFactory.CreateText(banner, "ObjectiveLine",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, 0f, -27f, -100f, 30f),
                "", 21, FontStyles.Italic, TextAlignmentOptions.Left);
            objective.font = GameFonts.Load(GameFonts.Body);
            objective.color = LobbyStyle.BodyText;

            var updater = banner.gameObject.AddComponent<CaseObjectiveBannerUpdater>();
            var so = new SerializedObject(updater);
            so.FindProperty("_label").objectReferenceValue = objective;
            // The frame is G3MM4's own interface, so it speaks Spanish (GDD section 3);
            // objective titles are case data and stay as written.
            so.FindProperty("_objectiveFormat").stringValue = "<color=#7FE6FF>OBJETIVO ›</color> {0}";
            so.FindProperty("_idleText").stringValue = "<color=#7FE6FF>OBJETIVO ›</color> explora el vestíbulo y escanea lo que te llame la atención.";
            so.FindProperty("_completedText").stringValue = "<color=#7FE6FF>CASO CERRADO ›</color> vuelve al Lobby para informar a Marius.";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMotes(Transform root)
        {
            var layer = Room404UIFactory.CreatePanel(root, "AmbientMotes", Room404UIFactory.StretchFull());
            var image = layer.GetComponent<Image>();
            image.enabled = false;
            image.raycastTarget = false;
            var motes = layer.gameObject.AddComponent<UIAmbientMotes>();
            var so = new SerializedObject(motes);
            so.FindProperty("_sprite").objectReferenceValue = Room404UIFactory.LoadSprite(GlowSprite, null);
            so.FindProperty("_count").intValue = 22;
            so.FindProperty("_maxAlpha").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
