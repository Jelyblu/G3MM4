using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static G3MM4.Editor.Utilities.Room404UIFactory;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// Builds the screen-space UI overlay for Case02Test: header
    /// (title + Return to Lobby), objective banner (auto-updates via
    /// <see cref="CaseController.ObjectiveChanged"/>), and the
    /// decision panel that opens when the current objective becomes
    /// MakeDecision. Uses the same panel factory as Room404 for a
    /// consistent look.
    ///
    /// The <see cref="CaseInterestInspectionUI"/> is deferred: it lives
    /// inside <c>InterrogationGameUI</c>'s prefab and is already
    /// FindFirstObjectByType-able by
    /// <see cref="CaseInterestObject2D"/> at Awake. If you want a fully
    /// scaffolded inspection card, drop the Case01 InspectionUI prefab
    /// into the scene manually — the scan flow degrades gracefully
    /// without it.
    /// </summary>
    internal static class Case02TestSceneUI
    {
        private const string UiFondoPath = "Assets/Gemma/Graphics/UI/Fondo.png";
        private const string UiHeaderPath = "Assets/Gemma/Graphics/UI/ContenedorLargo1.png";
        private const string UiFooterPath = "Assets/Gemma/Graphics/UI/ContenedorLargo0.png";

        public static void Build(Transform canvasRoot, CaseData caseData, Case02TestSceneSystems systems)
        {
            var header = BuildHeader(canvasRoot, caseData, systems);
            _ = header;
            BuildObjectiveBanner(canvasRoot, caseData, systems);
            BuildDecisionPanel(canvasRoot, caseData, systems);
            BuildReconstructionReopenButton(canvasRoot, systems);
        }

        // Lets the player reopen the simulation after closing or failing it.
        private static void BuildReconstructionReopenButton(Transform root, Case02TestSceneSystems systems)
        {
            if (systems.ReconstructionBinder == null) return;
            var btn = CreateButton(root, "ReopenReconstructionButton",
                Anchored(0.5f, 1f, 0.5f, 1f, 0f, -184f, 320f, 44f),
                "Abrir simulación", new Color(0f, 0.45f, 0.5f, 1f));
            UnityEventTools.AddPersistentListener(btn.onClick, systems.ReconstructionBinder.OpenCurrentPuzzle);
            SerializedFields.SetObject(systems.ReconstructionBinder, "_reopenButton", btn.gameObject);
            btn.gameObject.SetActive(false);
        }

        // ── Header (title + return to lobby) ─────────────────────────

        private static RectTransform BuildHeader(Transform root, CaseData caseData, Case02TestSceneSystems systems)
        {
            var header = CreateSpritePanel(root, "HeaderFrame",
                Anchored(0.5f, 1f, 0.5f, 1f, 0f, -50f, 1120f, 82f),
                UiHeaderPath, "ContenedorLargo1_0",
                new Color(0.95f, 0.98f, 1f, 0.96f), Image.Type.Sliced);

            var title = CreateText(header, "Title",
                Anchored(0f, 0.5f, 0f, 0.5f, 260f, 8f, 620f, 34f),
                $"CASE 02 · {caseData.Title.ToUpperInvariant()}", 22, FontStyles.Bold, TextAlignmentOptions.Left);
            title.color = new Color(1f, 0.72f, 0.32f, 1f);

            var subtitle = CreateText(header, "Subtitle",
                Anchored(0f, 0.5f, 0f, 0.5f, 260f, -22f, 620f, 22f),
                "sector 7 · silk loom · bio-alchemy shell",
                13, FontStyles.Italic, TextAlignmentOptions.Left);
            subtitle.color = new Color(0.55f, 0.9f, 1f, 0.86f);

            var returnBtn = CreateButton(header, "ReturnToLobbyButton",
                Anchored(1f, 0.5f, 1f, 0.5f, -140f, 0f, 220f, 46f),
                "Return to Lobby", new Color(0.12f, 0.28f, 0.42f, 1f));
            returnBtn.onClick.AddListener(() => SceneManager.LoadScene("Lobby"));
            return header;
        }

        // ── Objective banner (auto-updates via CaseController event) ─

        private static void BuildObjectiveBanner(Transform root, CaseData caseData, Case02TestSceneSystems systems)
        {
            var banner = CreateSpritePanel(root, "ObjectiveBanner",
                Anchored(0.5f, 1f, 0.5f, 1f, 0f, -128f, 720f, 42f),
                UiFooterPath, "ContenedorLargo0_0",
                new Color(0.10f, 0.14f, 0.20f, 0.92f), Image.Type.Sliced);

            var label = CreateText(banner, "Objective",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 680f, 30f),
                "Objective: — awaiting case start —", 14, FontStyles.Bold, TextAlignmentOptions.Center);
            label.color = new Color(0.62f, 0.95f, 1f, 1f);

            // Attach the tiny helper MonoBehaviour that keeps the banner
            // text in sync with CaseController.CurrentObjective.
            var updater = banner.gameObject.AddComponent<CaseObjectiveBannerUpdater>();
            SerializedFields.SetObject(updater, "_caseController", systems.Controller);
            SerializedFields.SetObject(updater, "_label", label);
        }

        // ── Decision panel (opens when objective type == MakeDecision) ─

        private static void BuildDecisionPanel(Transform root, CaseData caseData, Case02TestSceneSystems systems)
        {
            var panel = CreateSpritePanel(root, "DecisionPanel",
                Anchored(0.5f, 0f, 0.5f, 0f, 0f, 100f, 1000f, 200f),
                UiFondoPath, "Fondo_0",
                new Color(0.95f, 0.98f, 1f, 0.96f), Image.Type.Sliced);

            var header = CreateText(panel, "Header",
                Anchored(0.5f, 1f, 0.5f, 1f, 0f, -30f, 900f, 30f),
                "Decide the Loom's fate", 20, FontStyles.Bold, TextAlignmentOptions.Center);
            header.color = new Color(0.98f, 0.42f, 0.28f, 1f);

            var decisionRow = CreatePanel(panel, "DecisionRow",
                Anchored(0.5f, 0f, 0.5f, 0f, 0f, 30f, 960f, 110f));
            decisionRow.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            for (int i = 0; i < caseData.Endings.Length && i < 2; i++)
            {
                int idx = i;
                var ending = caseData.Endings[i];
                float x = i == 0 ? -240f : 240f;
                Color tint = i == 0
                    ? new Color(0.20f, 0.44f, 0.62f, 1f)   // Sterile Ledger (order / cool)
                    : new Color(0.72f, 0.30f, 0.24f, 1f);  // Wire the Loom (rebellion / warm)
                var btn = CreateButton(decisionRow, $"End_{idx}_{ending.EndingId}",
                    Anchored(0.5f, 0.5f, 0.5f, 0.5f, x, 0f, 420f, 90f),
                    ending.Title.ToUpperInvariant(), tint);
                var controller = systems.Controller;
                btn.onClick.AddListener(() => CaseDecisionRunner.PickEnding(controller, idx));
            }

            // Wire the "show only when MakeDecision" behavior via a tiny helper.
            var visibility = panel.gameObject.AddComponent<CaseDecisionPanelVisibility>();
            SerializedFields.SetObject(visibility, "_caseController", systems.Controller);
            SerializedFields.SetObject(visibility, "_panel", panel.gameObject);
            panel.gameObject.SetActive(false);
        }
    }
}
