using System;
using System.Collections.Generic;
using System.IO;
using G3MM4.Gameplay.Lobby.Data;
using UnityEngine;
using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Gameplay.Lobby.Runtime
{
    /// <summary>
    /// JSON persistence for <see cref="LobbyState"/> under
    /// <see cref="Application.persistentDataPath"/>. One file per player
    /// slot; slot 0 is the default. Fail-soft: read errors return a fresh
    /// empty state (with a warning log) rather than crashing the game.
    /// </summary>
    public static class LobbySaveService
    {
        private const string FileNameFormat = "g3mm4_lobby_slot{0}.json";

        public static string PathForSlot(int slot) =>
            Path.Combine(Application.persistentDataPath, string.Format(FileNameFormat, slot));

        /// <summary>Load the state at the given slot, or a fresh empty one.</summary>
        public static LobbyState Load(int slot = 0)
        {
            string path = PathForSlot(slot);
            if (!File.Exists(path)) return new LobbyState();

            try
            {
                string json = File.ReadAllText(path);
                var state = JsonUtility.FromJson<LobbyState>(json);
                if (state == null) throw new Exception("JsonUtility returned null — likely corrupted file.");
                MigrateIfNeeded(state);
                return state;
            }
            catch (Exception ex)
            {
                // Preserve the corrupted file before the next Save overwrites it.
                string corrupted = path + ".corrupted";
                try
                {
                    if (File.Exists(corrupted)) File.Delete(corrupted);
                    File.Move(path, corrupted);
                    Debug.LogWarning($"[LobbySaveService] Load failed for slot {slot}: {ex.Message}. Original preserved at {corrupted}. Returning fresh state.");
                }
                catch (Exception moveEx)
                {
                    Debug.LogWarning($"[LobbySaveService] Load failed for slot {slot}: {ex.Message}. Could not preserve corrupted file ({moveEx.Message}). Returning fresh state.");
                }
                return new LobbyState();
            }
        }

        /// <summary>Serialize and persist the state atomically. Uses
        /// <see cref="File.Replace(string,string,string)"/> so a crash between
        /// steps can be recovered from the <c>.bak</c> file; when the target
        /// doesn't exist yet, falls back to <see cref="File.Move(string,string)"/>.</summary>
        public static void Save(LobbyState state, int slot = 0)
        {
            if (state == null) return;

            string path = PathForSlot(slot);
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            try
            {
                string json = JsonUtility.ToJson(state, prettyPrint: true);
                File.WriteAllText(tmp, json);
                if (File.Exists(path))
                {
                    // Replace is atomic on Windows/NTFS: the tmp becomes the
                    // primary, the previous primary is preserved as .bak, and
                    // if we crash mid-op the previous file is intact.
                    File.Replace(tmp, path, bak);
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LobbySaveService] Save failed for slot {slot}: {ex.Message}");
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* best-effort cleanup */ }
            }
        }

        /// <summary>
        /// Delete the save file for a slot. Used for "New game" flows and
        /// tests. Missing file is not an error.
        /// </summary>
        public static void Clear(int slot = 0)
        {
            string path = PathForSlot(slot);
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbySaveService] Clear failed for slot {slot}: {ex.Message}");
            }
        }

        private static void MigrateIfNeeded(LobbyState state)
        {
            // v0 → v1: no changes yet; stamp version so future loads see it.
            if (state.schemaVersion < 1) state.schemaVersion = 1;

            // v1 → v2: equippedShardIds added (shard loadout). Older files
            // have no such key, so make sure the list exists and is empty.
            if (state.schemaVersion < 2)
            {
                state.equippedShardIds ??= new List<string>();
                state.schemaVersion = 2;
            }

            // v2 → v3: interrogationDifficulty added. Older players had only
            // free chat, so keep them there rather than changing their game.
            if (state.schemaVersion < 3)
            {
                state.interrogationDifficulty = InterrogationDifficulty.Hard;
                state.schemaVersion = 3;
            }
            state.completedCaseIds ??= new List<string>();
            state.selectedEndingIdsByCase ??= new List<string>();
            state.discoveredShardIds ??= new List<string>();
            state.equippedShardIds ??= new List<string>();
        }
    }
}
