using System;
using System.IO;

namespace G3MM4.Lobby
{
    /// <summary>
    /// JSON persistence for <see cref="LobbyState"/>: one file per slot
    /// (<c>g3mm4_lobby_slot{N}.json</c>, the Unity name) in a directory. Fail-soft: a file that
    /// can't be read is kept as <c>.corrupted</c> and a fresh state comes back, so the next save
    /// never overwrites it. Writes are atomic: a temp file replaces the save, keeping a <c>.bak</c>.
    /// </summary>
    public sealed class LobbySaveStore
    {
        private const string FileNameFormat = "g3mm4_lobby_slot{0}.json";

        public LobbySaveStore(string directory, Action<string> warn = null, Action<string> error = null)
        {
            Directory = directory;
            _warn = warn ?? (_ => { });
            _error = error ?? (_ => { });
        }

        public string Directory { get; }
        private readonly Action<string> _warn;
        private readonly Action<string> _error;

        public string PathForSlot(int slot) => Path.Combine(Directory, string.Format(FileNameFormat, slot));

        /// <summary>The state at the given slot, or a fresh empty one.</summary>
        public LobbyState Load(int slot = 0)
        {
            string path = PathForSlot(slot);
            if (!File.Exists(path)) return new LobbyState();

            try
            {
                var state = LobbyStateJson.FromJson(File.ReadAllText(path));
                if (state == null) throw new Exception("The save parsed to null, likely a corrupted file.");
                LobbyStateJson.MigrateIfNeeded(state);
                return state;
            }
            catch (Exception ex)
            {
                string corrupted = path + ".corrupted";
                try
                {
                    if (File.Exists(corrupted)) File.Delete(corrupted);
                    File.Move(path, corrupted);
                    _warn($"[LobbySaveService] Load failed for slot {slot}: {ex.Message}. Original preserved at {corrupted}. Returning fresh state.");
                }
                catch (Exception moveEx)
                {
                    _warn($"[LobbySaveService] Load failed for slot {slot}: {ex.Message}. Could not preserve corrupted file ({moveEx.Message}). Returning fresh state.");
                }
                return new LobbyState();
            }
        }

        /// <summary>
        /// Serializes and persists the state atomically with <see cref="File.Replace(string,string,string)"/>
        /// (a rename on Unix), so a crash leaves either the old or the new file, plus the <c>.bak</c>.
        /// </summary>
        public void Save(LobbyState state, int slot = 0)
        {
            if (state == null) return;

            string path = PathForSlot(slot);
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                File.WriteAllText(tmp, LobbyStateJson.ToJson(state));
                if (File.Exists(path)) File.Replace(tmp, path, bak);
                else File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                _error($"[LobbySaveService] Save failed for slot {slot}: {ex.Message}");
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* best-effort cleanup */ }
            }
        }

        /// <summary>Deletes a slot's save ("new game" and tests). A missing file is not an error.</summary>
        public void Clear(int slot = 0)
        {
            string path = PathForSlot(slot);
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex)
            {
                _warn($"[LobbySaveService] Clear failed for slot {slot}: {ex.Message}");
            }
        }
    }
}
