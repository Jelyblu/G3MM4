using System.Collections.Generic;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    // The only way game code reaches a CaseController it was not handed. See "Cómo llega cada nodo"
    // in documentacion/Systems/cases.md.
    public partial class CaseController
    {
        private static readonly HashSet<string> s_warnedUnwired = new();

        /// <summary>
        /// The persisted controller, else the first one in the tree. Only <see cref="Resolve"/>
        /// and the headless test drivers (which observe whatever case is running) read it.
        /// </summary>
        internal static CaseController Active
        {
            get
            {
                if (s_activeController != null && IsInstanceValid(s_activeController))
                    return s_activeController;

                s_activeController = SceneQuery.FindFirst<CaseController>(Engine.GetMainLoop() as SceneTree);
                return s_activeController;
            }
        }

        /// <summary>
        /// The controller <paramref name="from"/> should use: its exported reference if valid,
        /// else the running case. The fallback is designed only for a scene loaded after the
        /// case's own scene that shares its persisted controller (Case01's Room 404); a node
        /// inside the controller's own scene should have been wired, so that warns once.
        /// </summary>
        public static CaseController Resolve(Node from, CaseController exported)
        {
            if (exported != null && IsInstanceValid(exported)) return exported;
            var active = Active;
            if (active != null && from != null && !active.IsSharedFromAnotherScene(from))
                WarnUnwired(from);
            return active;
        }

        private bool IsSharedFromAnotherScene(Node from)
        {
            if (_homeScene == null || !IsInstanceValid(_homeScene)) return true;
            return _homeScene != from && !_homeScene.IsAncestorOf(from);
        }

        private static void WarnUnwired(Node from)
        {
            string path = from.IsInsideTree() ? from.GetPath().ToString() : from.Name.ToString();
            if (!s_warnedUnwired.Add(path)) return;
            GD.PushWarning($"[CaseController] '{path}' ({from.GetType().Name}) has no CaseController wired; " +
                           "falling back to the running case. Wire its CaseController export in the scene.");
        }
    }
}
