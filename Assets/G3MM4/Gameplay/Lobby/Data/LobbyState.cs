using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Gameplay.Lobby.Data
{
    /// <summary>
    /// Persistent player progress state across cases. Plain
    /// <see cref="SerializableAttribute"/> class (NOT ScriptableObject) so
    /// changes made in Play Mode survive stop-and-restart and can be saved
    /// to <c>persistentDataPath</c> as JSON. The
    /// <see cref="G3MM4.Gameplay.Lobby.Runtime.LobbyController"/> owns one
    /// instance and reads/writes it via
    /// <see cref="G3MM4.Gameplay.Lobby.Runtime.LobbySaveService"/>.
    /// </summary>
    [Serializable]
    public class LobbyState
    {
        /// <summary>Case ids the player has completed at least once (in any ending).</summary>
        public List<string> completedCaseIds = new List<string>();

        /// <summary>
        /// One entry per finished case: the ending id the player picked.
        /// Keyed as parallel list (index-matched with completedCaseIds).
        /// Kept as parallel list because Unity's JsonUtility doesn't
        /// serialize dictionaries.
        /// </summary>
        public List<string> selectedEndingIdsByCase = new List<string>();

        /// <summary>Rune shard ids the player has discovered — union across cases.</summary>
        public List<string> discoveredShardIds = new List<string>();

        /// <summary>
        /// Shard ids installed in G3MM4's loadout (GDD §5.5), in install
        /// order. Always a subset of <see cref="discoveredShardIds"/>.
        /// </summary>
        public List<string> equippedShardIds = new List<string>();

        /// <summary>Id of the last case the player was inside (empty on fresh save).</summary>
        public string lastActiveCaseId = "";

        /// <summary>How many interrogation encounters the player won (any NPC).</summary>
        public int npcsInterrogated;

        /// <summary>How many translation puzzles solved successfully.</summary>
        public int translationPuzzlesSolved;

        /// <summary>
        /// Help level for interrogations, chosen in the Lobby and applied to
        /// every case. Stored as the enum's number.
        /// </summary>
        public InterrogationDifficulty interrogationDifficulty = InterrogationDifficulty.Hard;

        /// <summary>Save schema version — bump when the shape here changes.</summary>
        public int schemaVersion = 3;

        // ── Convenience accessors ───────────────────────────────────────

        public bool HasCompleted(string caseId) => completedCaseIds.Contains(caseId);
        public bool HasDiscovered(string shardId) => discoveredShardIds.Contains(shardId);

        public string EndingFor(string caseId)
        {
            int i = completedCaseIds.IndexOf(caseId);
            return (i >= 0 && i < selectedEndingIdsByCase.Count) ? selectedEndingIdsByCase[i] : "";
        }

        public void MarkCompleted(string caseId, string endingId)
        {
            if (string.IsNullOrEmpty(caseId)) return;
            endingId ??= "";

            int i = completedCaseIds.IndexOf(caseId);
            if (i >= 0)
            {
                // Backfill any drift with empty strings for OTHER cases so
                // we only ever write the current endingId at index i itself.
                while (selectedEndingIdsByCase.Count <= i) selectedEndingIdsByCase.Add("");
                selectedEndingIdsByCase[i] = endingId;
                return;
            }
            completedCaseIds.Add(caseId);
            while (selectedEndingIdsByCase.Count < completedCaseIds.Count - 1)
                selectedEndingIdsByCase.Add("");
            selectedEndingIdsByCase.Add(endingId);
        }

        public bool IsEquipped(string shardId) => equippedShardIds.Contains(shardId);

        /// <summary>Replaces the saved loadout, dropping ids that were never discovered or repeat.</summary>
        public void SetEquippedShards(IEnumerable<string> shardIds)
        {
            equippedShardIds.Clear();
            if (shardIds == null) return;
            foreach (var id in shardIds)
                if (!string.IsNullOrEmpty(id) && discoveredShardIds.Contains(id) && !equippedShardIds.Contains(id))
                    equippedShardIds.Add(id);
        }

        public void AddDiscoveredShard(string shardId)
        {
            if (string.IsNullOrEmpty(shardId) || discoveredShardIds.Contains(shardId)) return;
            discoveredShardIds.Add(shardId);
        }
    }
}
