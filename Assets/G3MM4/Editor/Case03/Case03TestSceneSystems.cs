using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Lobby.Runtime;
using G3MM4.Gameplay.Translation.Runtime.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// Handles for the runtime "system" objects a Case03Test scene needs
    /// (the ones that don't belong in the visual world but MUST exist for
    /// the case to work): <see cref="CaseController"/> +
    /// <see cref="LobbyReturnBridge"/>, the shared
    /// <see cref="InterrogationGameUI"/> spawned from the
    /// InferenceEngine.prefab, the <see cref="CaseInterestInspectionUI"/>
    /// used by the scan flow, plus optional TranslationUI.
    /// </summary>
    internal struct Case03TestSceneSystems
    {
        public CaseController Controller;
        public LobbyReturnBridge ReturnBridge;
        public InterrogationGameUI InterrogationUI;
        public TranslationGameUI TranslationUI;
        public CaseInterestInspectionUI InspectionUI;
        public CaseRelevantObjectGate HollowayGate;

        /// <summary>Instantiate all system objects into the scene and
        /// wire the CaseController → Case03 asset. UI attachments are
        /// deferred to <see cref="Case03TestSceneUI.Build"/>.</summary>
        public static Case03TestSceneSystems Instantiate(Scene scene, CaseData caseData)
        {
            var handles = new Case03TestSceneSystems();

            // Case runtime + LobbyReturnBridge on their own GO.
            var runtimeGo = new GameObject("Case03_Runtime",
                typeof(CaseController), typeof(LobbyReturnBridge));
            SceneManager.MoveGameObjectToScene(runtimeGo, scene);

            handles.Controller = runtimeGo.GetComponent<CaseController>();
            var so = new SerializedObject(handles.Controller);
            so.FindProperty("_caseData").objectReferenceValue = caseData;
            so.FindProperty("_startOnAwake").boolValue = true;
            so.FindProperty("_persistAcrossScenes").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            handles.ReturnBridge = runtimeGo.GetComponent<LobbyReturnBridge>();
            var bso = new SerializedObject(handles.ReturnBridge);
            bso.FindProperty("_lobbySceneName").stringValue = "Lobby";
            bso.FindProperty("_returnDelaySeconds").floatValue = 5f;
            bso.ApplyModifiedPropertiesWithoutUndo();

            // A gate for Holloway — he's the endgame NPC, unlocked after
            // both scan objectives are complete. Nim + Cinder need no gate.
            var gateGo = new GameObject("Case03_HollowayGate", typeof(CaseRelevantObjectGate));
            SceneManager.MoveGameObjectToScene(gateGo, scene);
            handles.HollowayGate = gateGo.GetComponent<CaseRelevantObjectGate>();
            WireHollowayGate(handles.HollowayGate, caseData, handles.Controller);

            // Shared LLM UIs from prefabs.
            var firstNpc = caseData.Npcs != null && caseData.Npcs.Length > 0 ? caseData.Npcs[0] : null;
            handles.InterrogationUI = Case03TestSceneBuilder.InstantiateInterrogation(firstNpc);
            if (handles.InterrogationUI != null)
                SceneManager.MoveGameObjectToScene(handles.InterrogationUI.gameObject, scene);

            handles.TranslationUI = Case03TestSceneBuilder.InstantiateTranslationUi();
            if (handles.InterrogationUI != null)
                G3MM4.Editor.Interrogation.InterrogationAssistUIBuilder.Build(
                    handles.InterrogationUI,
                    G3MM4.Editor.Interrogation.InterrogationAssistUIBuilder.EnsureDecoder(handles.InterrogationUI));
            if (handles.TranslationUI != null)
                SceneManager.MoveGameObjectToScene(handles.TranslationUI.gameObject, scene);

            return handles;
        }

        private static void WireHollowayGate(CaseRelevantObjectGate gate, CaseData caseData, CaseController controller)
        {
            // CaseRelevantObjectGate resolves its CaseInterestObject2D refs on
            // Awake, so we only need to hand it the controller + narrative
            // strings. All Useful CaseInterestObject2D in the scene count as
            // "relevant" — once all are scanned, the gate unlocks Holloway.
            var so = new SerializedObject(gate);
            SerializedFields.SetObject(gate, "_caseController", controller);
            SerializedFields.SetString(gate, "_title", "Foundry Recon Complete");
            SerializedFields.SetString(gate, "_information",
                "You've read the ledger and walked the slag gate. The numbers don't add up, and Foreman Holloway knows it.");
            SerializedFields.SetString(gate, "_status", "Talk to Foreman Holloway");
            _ = so; // suppress "unused" — future-proofing if we switch to Apply()
        }
    }
}
