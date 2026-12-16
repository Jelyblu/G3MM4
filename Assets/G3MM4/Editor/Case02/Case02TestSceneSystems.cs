using G3MM4.Editor.Reconstruction;
using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using G3MM4.Gameplay.Lobby.Runtime;
using G3MM4.Gameplay.Reconstruction.Runtime.UI;
using G3MM4.Gameplay.Translation.Runtime.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// Handles for the runtime "system" objects a Case02Test scene needs
    /// (the ones that don't belong in the visual world but MUST exist for
    /// the case to work): <see cref="CaseController"/> +
    /// <see cref="LobbyReturnBridge"/>, the shared
    /// <see cref="InterrogationGameUI"/> spawned from the
    /// InferenceEngine.prefab, the <see cref="CaseInterestInspectionUI"/>
    /// used by the scan flow, the scene-reconstruction panel and its binder,
    /// plus optional TranslationUI.
    /// </summary>
    internal struct Case02TestSceneSystems
    {
        public CaseController Controller;
        public LobbyReturnBridge ReturnBridge;
        public InterrogationGameUI InterrogationUI;
        public TranslationGameUI TranslationUI;
        public CaseInterestInspectionUI InspectionUI;
        public CaseRelevantObjectGate SolaceGate;
        public ReconstructionGameUI ReconstructionUI;
        public CaseReconstructionBinder ReconstructionBinder;

        /// <summary>Instantiate all system objects into the scene and
        /// wire the CaseController → Case02 asset. UI attachments are
        /// deferred to <see cref="Case02TestSceneUI.Build"/>.</summary>
        public static Case02TestSceneSystems Instantiate(Scene scene, CaseData caseData)
        {
            var handles = new Case02TestSceneSystems();

            // Case runtime + LobbyReturnBridge on their own GO.
            var runtimeGo = new GameObject("Case02_Runtime",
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

            // A gate for Solace — she's the endgame NPC, unlocked after
            // both scan objectives are complete. Kade + Ori-8 need no gate.
            var gateGo = new GameObject("Case02_SolaceGate", typeof(CaseRelevantObjectGate));
            SceneManager.MoveGameObjectToScene(gateGo, scene);
            handles.SolaceGate = gateGo.GetComponent<CaseRelevantObjectGate>();
            WireSolaceGate(handles.SolaceGate, caseData, handles.Controller);

            // Shared LLM UIs from prefabs.
            var firstNpc = caseData.Npcs != null && caseData.Npcs.Length > 0 ? caseData.Npcs[0] : null;
            handles.InterrogationUI = Case02TestSceneBuilder.InstantiateInterrogation(firstNpc);
            if (handles.InterrogationUI != null)
                SceneManager.MoveGameObjectToScene(handles.InterrogationUI.gameObject, scene);

            handles.TranslationUI = Case02TestSceneBuilder.InstantiateTranslationUi();
            if (handles.InterrogationUI != null)
                G3MM4.Editor.Interrogation.InterrogationAssistUIBuilder.Build(
                    handles.InterrogationUI,
                    G3MM4.Editor.Interrogation.InterrogationAssistUIBuilder.EnsureDecoder(handles.InterrogationUI));
            if (handles.TranslationUI != null)
                SceneManager.MoveGameObjectToScene(handles.TranslationUI.gameObject, scene);

            handles.ReconstructionUI = InstantiateReconstructionUi(scene);
            handles.ReconstructionBinder = BuildReconstructionBinder(scene, handles);

            return handles;
        }

        private static ReconstructionGameUI InstantiateReconstructionUi(Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReconstructionUIPrefabBuilder.PrefabPath);
            if (prefab == null) prefab = ReconstructionUIPrefabBuilder.BuildAndSave();
            if (prefab == null) return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "Case02_ReconstructionUI";
            return instance.GetComponent<ReconstructionGameUI>();
        }

        // Opens the panel when the ReconstructScene objective arrives, but only
        // once the interrogation window is closed.
        private static CaseReconstructionBinder BuildReconstructionBinder(Scene scene, Case02TestSceneSystems handles)
        {
            if (handles.ReconstructionUI == null) return null;
            var go = new GameObject("Case02_ReconstructionBinder", typeof(CaseReconstructionBinder));
            SceneManager.MoveGameObjectToScene(go, scene);
            var binder = go.GetComponent<CaseReconstructionBinder>();
            SerializedFields.SetObject(binder, "_caseController", handles.Controller);
            SerializedFields.SetObject(binder, "_reconstructionUI", handles.ReconstructionUI);

            var interrogationRoot = handles.InterrogationUI != null
                ? SerializedFields.GetObject<GameObject>(handles.InterrogationUI, "_uiRoot")
                : null;
            var so = new SerializedObject(binder);
            var blockers = so.FindProperty("_waitWhileActive");
            blockers.arraySize = interrogationRoot != null ? 1 : 0;
            if (interrogationRoot != null)
                blockers.GetArrayElementAtIndex(0).objectReferenceValue = interrogationRoot;
            so.ApplyModifiedPropertiesWithoutUndo();
            return binder;
        }

        private static void WireSolaceGate(CaseRelevantObjectGate gate, CaseData caseData, CaseController controller)
        {
            // CaseRelevantObjectGate resolves its CaseInterestObject2D refs on
            // Awake, so we only need to hand it the controller + narrative
            // strings. All Useful CaseInterestObject2D in the scene count as
            // "relevant" — once all are scanned, the gate unlocks Solace.
            var so = new SerializedObject(gate);
            SerializedFields.SetObject(gate, "_caseController", controller);
            SerializedFields.SetString(gate, "_title", "Silk Loom Recon Complete");
            SerializedFields.SetString(gate, "_information",
                "You've read the paperwork and scanned the surgical tray. Dr. Solace will see you now.");
            SerializedFields.SetString(gate, "_status", "Talk to Dr. Solace");
            _ = so; // suppress "unused" — future-proofing if we switch to Apply()
        }
    }
}
