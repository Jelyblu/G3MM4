using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static G3MM4.Editor.Utilities.Room404UIFactory;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Builds the Room 404 scene UI (backdrop, main frame, header, case
    /// panel, status chips, decision footer) and wires the runtime
    /// <see cref="Room404SceneController"/>. Uses
    /// <see cref="Room404UIFactory"/> for primitives and
    /// <see cref="Room404VesperVisuals"/> for the Vesper-specific assets.
    /// </summary>
    public static class Room404SceneBuilder
    {
        // ── Sprite paths ────────────────────────────────────────────────

        private const string UiFondoPath = "Assets/Gemma/Graphics/UI/Fondo.png";
        private const string UiContainerWidePath = "Assets/Gemma/Graphics/UI/ContenedorGrande.png";
        private const string UiContainerLongPath = "Assets/Gemma/Graphics/UI/ContenedorLargo0.png";
        private const string UiContainerLongAccentPath = "Assets/Gemma/Graphics/UI/ContenedorLargo1.png";
        private const string UiAiEmblemPath = "Assets/Gemma/Graphics/UI/EmblemaIA2.png";
        private const string UiLeftEmblemPath = "Assets/Gemma/Graphics/UI/emblema_izquierdo_verde_sin_fondo.png";
        private const string UiNeutralIndicatorPath = "Assets/Gemma/Graphics/UI/indicador_neutral_verde_sin_fondo.png";
        private const string UiGoldMarkerPath = "Assets/Gemma/Graphics/UI/marcador_dorado_verde_sin_fondo.png";
        private const string RoomPreviewPath = "Assets/Gemma/Graphics/Scenarios/Room404.png";

        public static void BuildAndWire(
            Scene scene, Room404SceneController controller,
            NPCProfile eidolonProfile, InterrogationGameUI eidolonUi,
            Canvas canvas, string caseSceneName, string caseScenePath)
        {
            var backdrop = CreatePanel(canvas.transform, "Backdrop", StretchFull());
            backdrop.GetComponent<Image>().color = new Color(0.005f, 0.008f, 0.012f, 0.82f);

            var background = CreateSpritePanel(backdrop, "MainFrame",
                StretchWithPadding(34f, 26f, 34f, 26f),
                UiFondoPath, "Fondo_0",
                new Color(1f, 1f, 1f, 0.96f), Image.Type.Sliced);

            CreateSpriteImage(background, "RoomPreview",
                StretchWithPadding(84f, 102f, 84f, 106f),
                RoomPreviewPath, "Room404_0",
                new Color(1f, 1f, 1f, 0.34f), false);

            var scanVeil = CreatePanel(background, "ScanVeil",
                StretchWithPadding(96f, 118f, 96f, 126f));
            scanVeil.GetComponent<Image>().color = new Color(0f, 0.64f, 0.62f, 0.085f);

            var header = BuildHeader(background, out TextMeshProUGUI title, out Button returnButton);
            var caseHandles = BuildCasePanel(background);
            Room404VesperVisuals.CreateStatusCard(background);
            var footerHandles = BuildDecisionFooter(background);

            WireController(controller, background, title, caseHandles, footerHandles, returnButton,
                eidolonProfile, eidolonUi, caseSceneName, caseScenePath);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ── Header ──────────────────────────────────────────────────────

        private static RectTransform BuildHeader(RectTransform bg, out TextMeshProUGUI title, out Button returnButton)
        {
            var header = CreateSpritePanel(bg, "HeaderFrame",
                Anchored(0.5f, 1f, 0.5f, 1f, 0f, -70f, 1030f, 92f),
                UiContainerLongAccentPath, "ContenedorLargo1_0",
                new Color(0.95f, 0.98f, 1f, 0.98f), Image.Type.Sliced);

            CreateSpriteImage(header, "HeaderEmblem",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -460f, 0f, 64f, 64f),
                UiAiEmblemPath, "EmblemaIA2_0",
                new Color(0.7f, 1f, 1f, 0.95f), true);

            CreateSpriteImage(header, "HeaderMarker",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 312f, 0f, 40f, 40f),
                UiGoldMarkerPath, "marcador_dorado_verde_sin_fondo_0",
                new Color(1f, 0.78f, 0.36f, 0.92f), true);

            title = CreateText(header, "Title",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -178f, 14f, 610f, 40f),
                "Room 404", 34, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = new Color(0.92f, 0.98f, 1f, 1f);

            var subtitle = CreateText(header, "Subtitle",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -177f, -22f, 610f, 24f),
                "encrypted companion link / private suite", 15, FontStyles.Bold, TextAlignmentOptions.Left);
            subtitle.color = new Color(0.45f, 0.95f, 1f, 0.86f);

            returnButton = CreateButton(header, "ReturnButton",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 430f, 0f, 150f, 48f),
                "Back", new Color(0.11f, 0.22f, 0.26f, 1f));
            return header;
        }

        // ── Case panel ──────────────────────────────────────────────────

        private struct CaseHandles
        {
            public TextMeshProUGUI Objective, Truth, Context;
        }

        private static CaseHandles BuildCasePanel(Transform parent)
        {
            var casePanel = CreateSpritePanel(parent, "CasePanel",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -225f, 24f, 700f, 384f),
                UiContainerWidePath, "ContenedorGrande_0",
                new Color(0.92f, 0.96f, 1f, 0.94f), Image.Type.Sliced);

            CreateSpriteImage(casePanel, "CaseStatusIcon",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -292f, 148f, 34f, 34f),
                UiNeutralIndicatorPath, "indicador_neutral_verde_sin_fondo_0",
                new Color(0.68f, 1f, 1f, 0.92f), true);

            var caseHeader = CreateText(casePanel, "CaseHeader",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 25f, 148f, 560f, 26f),
                "INVESTIGATION STATUS", 16, FontStyles.Bold, TextAlignmentOptions.Left);
            caseHeader.color = new Color(0.48f, 0.96f, 1f, 0.88f);

            var objective = CreateText(casePanel, "Objective",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 96f, 610f, 50f),
                "Objective: talk to Eidolon-404 before deciding Vesper's fate.",
                16, FontStyles.Bold, TextAlignmentOptions.Left);
            objective.color = new Color(0.62f, 0.93f, 1f, 1f);
            objective.textWrappingMode = TextWrappingModes.Normal;

            var truth = CreateText(casePanel, "Truth",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 40f, 610f, 50f),
                "A private companion link is still active. Hear Eidolon-404 before choosing.",
                17, FontStyles.Bold, TextAlignmentOptions.Left);
            truth.color = new Color(1f, 0.84f, 0.42f, 1f);
            truth.textWrappingMode = TextWrappingModes.Normal;

            var context = CreateText(casePanel, "Context",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, -42f, 610f, 78f),
                "Crystal Vows and Neon Lies\nSilas suspects Vesper. The room evidence points to a private companion link.\nFinal decision locked until Eidolon-404 has spoken.",
                13, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            context.color = new Color(0.78f, 0.84f, 0.9f, 1f);
            context.textWrappingMode = TextWrappingModes.Normal;

            CreateStatusChip(casePanel, "RoomChip",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -214f, -130f, 160f, 36f),
                UiGoldMarkerPath, "marcador_dorado_verde_sin_fondo_0",
                "ROOM 404", new Color(1f, 0.86f, 0.5f, 1f));
            CreateStatusChip(casePanel, "SignalChip",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -8f, -130f, 186f, 36f),
                UiAiEmblemPath, "EmblemaIA2_0",
                "SECOND SIGNAL", new Color(0.54f, 0.96f, 1f, 1f));
            CreateStatusChip(casePanel, "LockChip",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 218f, -130f, 190f, 36f),
                UiNeutralIndicatorPath, "indicador_neutral_verde_sin_fondo_0",
                "VERDICT LOCKED", new Color(0.98f, 0.74f, 0.36f, 1f));

            return new CaseHandles { Objective = objective, Truth = truth, Context = context };
        }

        // ── Decision footer ─────────────────────────────────────────────

        private struct FooterHandles
        {
            public Button Talk, Expose, Protect;
            public RectTransform DecisionPanel;
            public TextMeshProUGUI DecisionStatus, Ending;
        }

        private static FooterHandles BuildDecisionFooter(Transform parent)
        {
            var footer = CreateSpritePanel(parent, "DecisionFooter",
                Anchored(0.5f, 0f, 0.5f, 0f, 0f, 76f, 1030f, 112f),
                UiContainerLongPath, "ContenedorLargo0_0",
                new Color(0.98f, 0.98f, 1f, 0.96f), Image.Type.Sliced);

            var decisionStatus = CreateText(footer, "DecisionStatus",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -66f, 20f, 500f, 32f),
                "Decision locked. Talk to Eidolon-404 first.",
                15, FontStyles.Bold, TextAlignmentOptions.Left);
            decisionStatus.color = new Color(0.95f, 0.74f, 0.34f, 1f);
            decisionStatus.textWrappingMode = TextWrappingModes.Normal;

            CreateSpriteImage(footer, "FooterEmblem",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -498f, 0f, 42f, 42f),
                UiLeftEmblemPath, "emblema_izquierdo_verde_sin_fondo_0",
                new Color(0.58f, 1f, 1f, 0.92f), true);

            var talk = CreateButton(footer, "TalkToEidolonButton",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -392f, -4f, 230f, 54f),
                "Talk to Eidolon", new Color(0.12f, 0.42f, 0.50f, 1f));

            var decisionPanel = CreatePanel(footer, "DecisionPanel",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 318f, -4f, 420f, 64f));
            decisionPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var protectBtn = CreateButton(decisionPanel, "ProtectVesperButton",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -104f, 0f, 190f, 52f),
                "Protect Vesper", new Color(0.10f, 0.46f, 0.30f, 1f));
            var exposeBtn = CreateButton(decisionPanel, "ExposeVesperButton",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 104f, 0f, 190f, 52f),
                "Expose Vesper", new Color(0.58f, 0.20f, 0.18f, 1f));
            decisionPanel.gameObject.SetActive(false);

            var ending = CreateText(footer, "Ending",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, -60f, -22f, 500f, 40f),
                "", 14, FontStyles.Bold, TextAlignmentOptions.Left);
            ending.color = new Color(0.82f, 1f, 0.74f, 1f);
            ending.textWrappingMode = TextWrappingModes.Normal;

            return new FooterHandles
            {
                Talk = talk, Expose = exposeBtn, Protect = protectBtn,
                DecisionPanel = decisionPanel,
                DecisionStatus = decisionStatus, Ending = ending
            };
        }

        // ── Wiring ──────────────────────────────────────────────────────

        private static void WireController(
            Room404SceneController controller, RectTransform background,
            TextMeshProUGUI title, CaseHandles caseHandles, FooterHandles footer,
            Button returnButton, NPCProfile eidolonProfile, InterrogationGameUI eidolonUi,
            string caseSceneName, string caseScenePath)
        {
            SerializedFields.SetObject(controller, "_solutionPanel", background.gameObject);
            SerializedFields.SetObject(controller, "_titleLabel", title);
            SerializedFields.SetObject(controller, "_objectiveLabel", caseHandles.Objective);
            SerializedFields.SetObject(controller, "_truthLabel", caseHandles.Truth);
            SerializedFields.SetObject(controller, "_contextLabel", caseHandles.Context);
            SerializedFields.SetObject(controller, "_returnButton", returnButton);
            SerializedFields.SetObject(controller, "_eidolonProfile", eidolonProfile);
            SerializedFields.SetObject(controller, "_eidolonInterrogationUI", eidolonUi);
            SerializedFields.SetObject(controller, "_talkToEidolonButton", footer.Talk);
            SerializedFields.SetObject(controller, "_decisionPanel", footer.DecisionPanel.gameObject);
            SerializedFields.SetObject(controller, "_decisionStatusLabel", footer.DecisionStatus);
            SerializedFields.SetObject(controller, "_endingLabel", footer.Ending);
            SerializedFields.SetObject(controller, "_exposeButton", footer.Expose);
            SerializedFields.SetObject(controller, "_protectButton", footer.Protect);
            SerializedFields.SetString(controller, "_exposeEndingId", "loyal_to_chaos");
            SerializedFields.SetString(controller, "_protectEndingId", "metal_heart");
            SerializedFields.SetBool(controller, "_completeCaseAfterDecision", true);
            SerializedFields.SetString(controller, "_returnSceneName", caseSceneName);
            SerializedFields.SetString(controller, "_returnScenePath", caseScenePath);
        }
    }

    /// <summary>
    /// Reflection-free writer for `[SerializeField]` fields via
    /// <see cref="SerializedObject"/>. Used by editor setup tools to wire
    /// scenes without hitting private fields directly.
    /// </summary>
    public static class SerializedFields
    {
        public static void SetObject(Object target, string name, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p != null) p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static T GetObject<T>(Object target, string name) where T : Object
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            return p != null ? p.objectReferenceValue as T : null;
        }

        public static void SetString(Object target, string name, string value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p != null) p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string name, bool value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
