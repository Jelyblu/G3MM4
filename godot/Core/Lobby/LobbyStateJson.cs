using System.Text.Json;
using G3MM4.Interrogation;

namespace G3MM4.Lobby
{
    /// <summary>
    /// JSON form of <see cref="LobbyState"/>, matching what Unity's
    /// JsonUtility read and wrote: field names as keys, enums as numbers,
    /// missing keys keep their defaults.
    /// </summary>
    public static class LobbyStateJson
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true,
        };

        public static string ToJson(LobbyState state) => JsonSerializer.Serialize(state, Options);

        /// <summary>Parsed state, or null for "null" input. Throws <see cref="JsonException"/> on malformed JSON.</summary>
        public static LobbyState FromJson(string json) => JsonSerializer.Deserialize<LobbyState>(json, Options);

        /// <summary>
        /// Brings an older save up to the current schema. v1 added the
        /// equipped loadout; v2 → v3 added the interrogation difficulty, and
        /// older players only had free chat, so they stay on Hard.
        /// </summary>
        public static void MigrateIfNeeded(LobbyState state)
        {
            if (state.schemaVersion < 1) state.schemaVersion = 1;

            if (state.schemaVersion < 2)
            {
                state.equippedShardIds ??= new System.Collections.Generic.List<string>();
                state.schemaVersion = 2;
            }

            if (state.schemaVersion < 3)
            {
                state.interrogationDifficulty = InterrogationDifficulty.Hard;
                state.schemaVersion = 3;
            }
            state.completedCaseIds ??= new System.Collections.Generic.List<string>();
            state.selectedEndingIdsByCase ??= new System.Collections.Generic.List<string>();
            state.discoveredShardIds ??= new System.Collections.Generic.List<string>();
            state.equippedShardIds ??= new System.Collections.Generic.List<string>();
        }
    }
}
