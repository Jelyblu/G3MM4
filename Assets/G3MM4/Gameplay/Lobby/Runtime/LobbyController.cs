using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using UnityEngine;
using G3MM4.Gameplay.Interrogation.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace G3MM4.Gameplay.Lobby.Runtime
{
    /// <summary>
    /// Hub controller for the Lobby scene: loads/saves player progress,
    /// exposes the case registry, and coordinates entering a chosen case.
    /// Singleton pattern: only one <see cref="LobbyController"/> is active
    /// at a time; <see cref="Active"/> makes it discoverable from other
    /// scenes that need to report completion.
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyController : MonoBehaviour
    {
        private static LobbyController s_active;

        [Header("Registry")]
        [SerializeField] private LobbyCaseRegistry _registry;

        [Header("Persistence")]
        [Tooltip("Save slot. Default 0 is the main slot; higher numbers reserved for future multi-profile support.")]
        [SerializeField] private int _saveSlot;

        [Tooltip("If true, LobbyController persists across scene loads. Recommended so a running case can call back into the Lobby to report completion.")]
        [SerializeField] private bool _persistAcrossScenes = true;

        [Header("Case scene resolution")]
        [Tooltip("Format used to resolve a case's runtime scene from its CaseId. Example: '{0}Test' → CaseId 'case01' resolves to 'case01Test'.")]
        [SerializeField] private string _caseSceneNameFormat = "{0}Test";

        [Tooltip("Editor Play Mode path for a case scene. {0} is the already-resolved scene name (WorldSceneName, or _caseSceneNameFormat applied to the CaseId), so it must not add a suffix of its own.")]
        [SerializeField] private string _caseScenePathFormat = "Assets/Gemma/Scenes/Test/{0}.unity";

        public event Action<LobbyState> StateChanged;
        public event Action<CaseData> CaseEntered;

        public LobbyState State { get; private set; }
        public LobbyCaseRegistry Registry => _registry;

        public static LobbyController Active => s_active;

        // ── Lifecycle ────────────────────────────────────────────────────

        private void Awake()
        {
            if (s_active != null && s_active != this)
            {
                Destroy(gameObject);
                return;
            }
            s_active = this;
            if (_persistAcrossScenes) DontDestroyOnLoad(gameObject);

            State = LobbySaveService.Load(_saveSlot);
        }

        private void OnDestroy()
        {
            if (s_active == this) s_active = null;
        }

        // ── Public API ───────────────────────────────────────────────────

        public bool IsAvailable(CaseData caseData) =>
            caseData != null && _registry != null && _registry.IsAvailable(caseData.CaseId, State);

        public bool HasCompleted(CaseData caseData) =>
            caseData != null && State != null && State.HasCompleted(caseData.CaseId);

        public string EndingFor(CaseData caseData) =>
            caseData != null && State != null ? State.EndingFor(caseData.CaseId) : "";

        /// <summary>
        /// Full availability status for a case (Locked / Available / InProgress / Completed).
        /// Uses <see cref="LobbyState.lastActiveCaseId"/> to detect InProgress.
        /// </summary>
        public CaseAvailability EvaluateAvailability(CaseData caseData) =>
            _registry != null && State != null
                ? _registry.Evaluate(caseData, State, State.lastActiveCaseId)
                : CaseAvailability.Locked;

        /// <summary>
        /// Human-readable list of prerequisites still missing for a locked case.
        /// Used by the case selection UI to render 'Requires: X, Y'.
        /// </summary>
        public string DescribeMissingPrerequisites(CaseData caseData) =>
            _registry != null ? _registry.DescribeMissingPrerequisites(caseData, State) : "";

        /// <summary>
        /// Enter a case: records it as the last-active for save continuity
        /// and loads the case scene. If the case isn't unlocked, does nothing
        /// and returns false.
        /// </summary>
        public bool EnterCase(CaseData caseData)
        {
            if (caseData == null || !IsAvailable(caseData)) return false;

            // Attempt the scene load FIRST — if the scene name doesn't map
            // to a real asset, don't leave the save pointing at an unloadable
            // case. Only persist lastActiveCaseId once the load actually
            // succeeds.
            InterrogationDifficultySession.Set(State.interrogationDifficulty);
            if (!LoadCaseScene(caseData)) return false;

            State.lastActiveCaseId = caseData.CaseId;
            Persist();
            CaseEntered?.Invoke(caseData);
            return true;
        }

        /// <summary>
        /// Called by a case-scene controller when the player finishes a
        /// case with a chosen ending. Idempotent: re-completing overwrites
        /// the recorded ending.
        /// </summary>
        public void ReportCaseCompleted(CaseData caseData, string endingId)
        {
            if (caseData == null || string.IsNullOrEmpty(caseData.CaseId)) return;

            State.MarkCompleted(caseData.CaseId, endingId ?? "");
            Persist();
        }

        public void ReportShardDiscovered(string shardId)
        {
            if (string.IsNullOrEmpty(shardId)) return;
            State.AddDiscoveredShard(shardId);
            State.translationPuzzlesSolved += 0; // placeholder for later hook
            Persist();
        }

        /// <summary>Saves the shard loadout chosen in the Lobby (see LobbyLoadoutController).</summary>
        public void SaveEquippedShards(IEnumerable<string> shardIds)
        {
            State.SetEquippedShards(shardIds);
            Persist();
        }

        /// <summary>Saves the interrogation help level chosen in the Lobby (see DifficultySelector).</summary>
        public void SetInterrogationDifficulty(InterrogationDifficulty difficulty)
        {
            if (State.interrogationDifficulty == difficulty) return;
            State.interrogationDifficulty = difficulty;
            Persist();
        }

        public void ReportNpcInterrogated()
        {
            State.npcsInterrogated++;
            Persist();
        }

        public void ReportTranslationPuzzleSolved()
        {
            State.translationPuzzlesSolved++;
            Persist();
        }

        /// <summary>Reset progress (for "new game" flows). Clears the save file.</summary>
        public void ResetProgress()
        {
            LobbySaveService.Clear(_saveSlot);
            State = new LobbyState();
            StateChanged?.Invoke(State);
        }

        // ── Internals ────────────────────────────────────────────────────

        private void Persist()
        {
            LobbySaveService.Save(State, _saveSlot);
            StateChanged?.Invoke(State);
        }

        private bool LoadCaseScene(CaseData caseData)
        {
            string sceneName = !string.IsNullOrWhiteSpace(caseData.WorldSceneName)
                ? caseData.WorldSceneName
                : string.Format(_caseSceneNameFormat, caseData.CaseId);
#if UNITY_EDITOR
            if (Application.isPlaying && !string.IsNullOrWhiteSpace(_caseScenePathFormat))
            {
                // _caseScenePathFormat always wins over the hardcoded
                // Assets/Gemma/Scenes/Test/ prefix. Use {0} to substitute
                // the sceneName the same way _caseSceneNameFormat does.
                string path = string.Format(_caseScenePathFormat, sceneName);
                if (!System.IO.File.Exists(path))
                {
                    Debug.LogError($"[LobbyController] Scene file not found: {path}");
                    return false;
                }
                EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            if (!Application.isPlaying) return false;
            // Runtime guard: SceneManager.LoadScene fails silently if the
            // scene isn't in Build Settings. GetSceneByName is only useful
            // for LOADED scenes, but SceneUtility.GetBuildIndexByScenePath
            // returns -1 for scenes not registered in Build Settings.
            if (UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(sceneName) < 0)
            {
                Debug.LogError($"[LobbyController] Scene '{sceneName}' is not in Build Settings — cannot load at runtime. Add it via File > Build Profiles > Scene List.");
                return false;
            }
            SceneManager.LoadScene(sceneName);
            return true;
        }
    }
}
