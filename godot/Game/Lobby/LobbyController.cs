using System;
using System.Collections.Generic;
using G3MM4.Game.Cases;
using G3MM4.Interrogation;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// Hub of the game between cases: loads and saves player progress, exposes the case registry
    /// and enters a chosen case. An autoload (res://Scenes/System/LobbyController.tscn), Godot's
    /// DontDestroyOnLoad singleton, so a running case can report back through <see cref="Active"/>.
    /// Not a [GlobalClass]: a global class may not share the autoload's name.
    /// </summary>
    public partial class LobbyController : Node
    {
        private static LobbyController s_active;

        [ExportGroup("Registry")]
        [Export] public LobbyCaseRegistry Registry { get; set; }

        [ExportGroup("Persistence")]
        /// <summary>Save slot. 0 is the main slot; higher numbers are for future profiles (and tests).</summary>
        [Export] public int SaveSlot { get; set; }

        [ExportGroup("Case scene resolution")]
        /// <summary>Scene name for a case without a WorldSceneName: "{0}Test" turns case id "case01" into "case01Test".</summary>
        [Export] public string CaseSceneNameFormat { get; set; } = LobbyCaseScenes.DefaultNameFormat;
        /// <summary>Path of a case scene; {0} is the resolved scene name. Godot loads by path, not by Build Settings name.</summary>
        [Export] public string CaseScenePathFormat { get; set; } = LobbyCaseScenes.DefaultPathFormat;

        public event Action<LobbyState> StateChanged;
        public event Action<CaseData> CaseEntered;

        public LobbyState State { get; private set; }

        public static LobbyController Active =>
            s_active != null && IsInstanceValid(s_active) ? s_active : null;

        // ── Lifecycle ────────────────────────────────────────────────────

        public override void _EnterTree()
        {
            if (Active != null && s_active != this)
            {
                QueueFree();
                return;
            }
            s_active = this;
            State ??= LobbySaveService.Load(SaveSlot);
        }

        public override void _Notification(int what)
        {
            if (what == NotificationPredelete && s_active == this) s_active = null;
        }

        // ── Public API ───────────────────────────────────────────────────

        public bool IsAvailable(CaseData caseData) =>
            caseData != null && Registry != null && Registry.IsAvailable(caseData.CaseId, State);

        public bool HasCompleted(CaseData caseData) =>
            caseData != null && State != null && State.HasCompleted(caseData.CaseId);

        public string EndingFor(CaseData caseData) =>
            caseData != null && State != null ? State.EndingFor(caseData.CaseId) : "";

        /// <summary>Locked / Available / InProgress / Completed; InProgress comes from <c>lastActiveCaseId</c>.</summary>
        public CaseAvailability EvaluateAvailability(CaseData caseData) =>
            Registry != null && State != null
                ? Registry.Evaluate(caseData, State, State.lastActiveCaseId)
                : CaseAvailability.Locked;

        /// <summary>Titles of the prerequisites a locked case still needs ("antes resuelve: X, Y").</summary>
        public string DescribeMissingPrerequisites(CaseData caseData) =>
            Registry != null ? Registry.DescribeMissingPrerequisites(caseData, State) : "";

        /// <summary>
        /// Enters a case: loads its scene and records it as the last active case. Does nothing and
        /// returns false when the case is locked or its scene does not exist.
        /// </summary>
        public bool EnterCase(CaseData caseData)
        {
            if (caseData == null || !IsAvailable(caseData)) return false;

            // Before the load, as Unity did: the case's interrogation assist reads it on entering.
            LobbyDifficultyHandoff.Apply(State);

            // Load first, so a case whose scene is missing never becomes the save's active case.
            var scene = LoadCaseScene(caseData);
            if (scene == null) return false;

            string previousCaseId = State.lastActiveCaseId;
            State.lastActiveCaseId = caseData.CaseId;
            Persist();
            // Before the change: Godot takes the Lobby scene out of the tree at once, and its
            // listeners (LobbyLoadoutController) must still hear this, as in Unity's deferred load.
            CaseEntered?.Invoke(caseData);
            var error = GetTree().ChangeSceneToPacked(scene);
            if (error == Error.Ok) return true;
            GD.PushError($"[LobbyController] Could not change to {scene.ResourcePath}: {error}.");
            // The scene never loaded: the case must not stay the save's active case, and the fade must undo itself.
            State.lastActiveCaseId = previousCaseId;
            Persist();
            return false;
        }

        /// <summary>Called when a case ends with an ending. Re-completing overwrites the recorded ending.</summary>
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
            Persist();
        }

        /// <summary>Saves the shard loadout chosen in the Lobby (see <see cref="LobbyLoadoutController"/>).</summary>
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

        /// <summary>Resets progress ("new game"): deletes the save file.</summary>
        public void ResetProgress()
        {
            LobbySaveService.Clear(SaveSlot);
            State = new LobbyState();
            StateChanged?.Invoke(State);
        }

        /// <summary>
        /// Switches to another save slot and loads it. Not in Unity, where the slot was fixed in the
        /// scene; the autoload is created once, so diagnostics use this to keep off the player's save.
        /// </summary>
        public void UseSaveSlot(int slot)
        {
            SaveSlot = slot;
            State = LobbySaveService.Load(slot);
            StateChanged?.Invoke(State);
        }

        // ── Internals ────────────────────────────────────────────────────

        private void Persist()
        {
            LobbySaveService.Save(State, SaveSlot);
            StateChanged?.Invoke(State);
        }

        private PackedScene LoadCaseScene(CaseData caseData)
        {
            string sceneName = LobbyCaseScenes.SceneName(caseData.WorldSceneName, caseData.CaseId, CaseSceneNameFormat);
            string path = LobbyCaseScenes.ScenePath(sceneName, CaseScenePathFormat);
            if (!ResourceLoader.Exists(path))
            {
                GD.PushError($"[LobbyController] Scene file not found: {path} (case '{caseData.CaseId}', scene '{sceneName}').");
                return null;
            }
            var scene = ResourceLoader.Load<PackedScene>(path);
            if (scene == null) GD.PushError($"[LobbyController] Could not load {path} as a scene.");
            return scene;
        }
    }
}
