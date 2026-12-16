using System.Collections.Generic;

namespace G3MM4.Lobby
{
    /// <summary>The numbers of the Lobby's "Cristal de Memoria" panel, worked out from the save and the registry.</summary>
    public static class LobbyStats
    {
        public static string OutOf(int value, int total) => total > 0 ? $"{value}/{total}" : value.ToString();

        /// <summary>
        /// Discovered shards over every shard some registered case offers. Only offered shards count,
        /// so the bar can actually reach full.
        /// </summary>
        public static void CountVocabulary(IEnumerable<string> offeredShardIds, LobbyState state, out int found, out int offered)
        {
            var ids = new HashSet<string>();
            if (offeredShardIds != null)
                foreach (var id in offeredShardIds)
                    if (!string.IsNullOrEmpty(id)) ids.Add(id);
            offered = ids.Count;
            found = 0;
            if (state == null) return;
            foreach (var id in ids) if (state.HasDiscovered(id)) found++;
        }

        /// <summary>Save files store ids ("case_01"); the panel shows them the way a player would say them.</summary>
        public static string FormatCaseId(string caseId)
        {
            if (string.IsNullOrEmpty(caseId)) return "—";
            return caseId.StartsWith("case_") ? "Caso " + caseId.Substring(5) : caseId;
        }
    }
}
