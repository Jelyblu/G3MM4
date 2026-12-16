using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby
{
    /// <summary>
    /// JSON persistence for <see cref="LobbyState"/> under <c>user://</c> (Unity's
    /// persistentDataPath): same file names and schema, atomic writes, fail-soft reads.
    /// The file handling is <see cref="LobbySaveStore"/> in Core.
    /// </summary>
    public static class LobbySaveService
    {
        private static LobbySaveStore Store => new LobbySaveStore(
            ProjectSettings.GlobalizePath("user://"), GD.PushWarning, GD.PushError);

        public static string PathForSlot(int slot) => Store.PathForSlot(slot);

        /// <summary>Load the state at the given slot, or a fresh empty one.</summary>
        public static LobbyState Load(int slot = 0) => Store.Load(slot);

        public static void Save(LobbyState state, int slot = 0) => Store.Save(state, slot);

        /// <summary>Delete the save file for a slot ("New game" flows and tests).</summary>
        public static void Clear(int slot = 0) => Store.Clear(slot);
    }
}
