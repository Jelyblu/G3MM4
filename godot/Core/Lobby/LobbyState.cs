using System.Collections.Generic;
using System.Text.Json.Serialization;
using G3MM4.Interrogation;

namespace G3MM4.Lobby
{
    /// <summary>
    /// Persistent player progress across cases, saved as JSON. Public fields
    /// with the Unity names keep the save schema of the Unity build, so old
    /// save files load unchanged.
    /// </summary>
    public class LobbyState
    {
        /// <summary>Case ids the player has completed at least once (in any ending).</summary>
        [JsonInclude] public List<string> completedCaseIds = new List<string>();

        /// <summary>
        /// The ending picked per finished case, index-matched with
        /// <see cref="completedCaseIds"/>. A parallel list rather than a
        /// dictionary because that is the schema Unity's JsonUtility wrote.
        /// </summary>
        [JsonInclude] public List<string> selectedEndingIdsByCase = new List<string>();

        /// <summary>Rune shard ids the player has discovered, across cases.</summary>
        [JsonInclude] public List<string> discoveredShardIds = new List<string>();

        /// <summary>
        /// Shard ids installed in G3MM4's loadout (GDD §5.5), in install
        /// order. Always a subset of <see cref="discoveredShardIds"/>.
        /// </summary>
        [JsonInclude] public List<string> equippedShardIds = new List<string>();

        /// <summary>Id of the last case the player was inside (empty on a fresh save).</summary>
        [JsonInclude] public string lastActiveCaseId = "";

        /// <summary>How many interrogation encounters the player won (any NPC).</summary>
        [JsonInclude] public int npcsInterrogated;

        /// <summary>How many translation puzzles were solved.</summary>
        [JsonInclude] public int translationPuzzlesSolved;

        /// <summary>Interrogation help level chosen in the Lobby, stored as the enum's number.</summary>
        [JsonInclude] public InterrogationDifficulty interrogationDifficulty = InterrogationDifficulty.Hard;

        /// <summary>Save schema version; bump when the shape here changes.</summary>
        [JsonInclude] public int schemaVersion = 3;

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
                // Pad drifted lists with empty endings so only index i itself
                // receives this ending; other cases keep theirs.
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
