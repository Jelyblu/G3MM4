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

        // The scene the controller was authored in; nodes outside it may share it only once it persisted out.
        private Node _homeScene;

        /// <summary>Missing-wire warnings so far; the flow tests assert it stays 0.</summary>
        internal static int UnwiredWarnings { get; private set; }

        /// <summary>
        /// The running case, for the headless test drivers in <c>Diagnostics/</c> only: they observe
        /// whatever case is running. Game code wires an export and calls <see cref="Resolve"/>.
        /// </summary>
        internal static CaseController RunningForDiagnostics => Active;

        private static CaseController Active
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
        /// The controller <paramref name="from"/> should use: its exported reference if valid and
        /// not a superseded copy, else the running case. The fallback is designed only for a scene
        /// that shares a controller persisted from an earlier scene (Case01's Room 404, and
        /// Case01Test reloaded from it); a node inside the controller's own scene should have been
        /// wired, so that warns once.
        /// </summary>
        public static CaseController Resolve(Node from, CaseController exported)
        {
            if (exported != null && IsInstanceValid(exported) && !exported.IsSuperseded) return exported;
            var active = Active;
            if (active != null && from != null && !active.IsSharedFromAnotherScene(from))
                WarnUnwired(from);
            return active;
        }

        /// <summary>
        /// The live counterpart of <paramref name="exported"/>, a node wired under a persisted
        /// controller. When a scene is reloaded (Case01Test from Room 404) its copy of the controller
        /// is superseded and frees itself with its children, so the node at the same path under the
        /// running controller is returned instead. Call it from <c>_Ready</c>, while the copy still exists.
        /// </summary>
        public static T ResolveChild<T>(T exported) where T : Node
        {
            if (exported == null || !IsInstanceValid(exported)) return exported;
            var copy = ControllerAbove(exported);
            if (copy == null || !copy.IsSuperseded) return exported;
            var active = Active;
            if (active == null || active == copy) return exported;
            return active.GetNodeOrNull<T>(copy.GetPathTo(exported)) ?? exported;
        }

        private static CaseController ControllerAbove(Node node)
        {
            for (Node parent = node.GetParent(); parent != null; parent = parent.GetParent())
                if (parent is CaseController controller) return controller;
            return null;
        }

        // Owner is set at instantiation, before any _EnterTree, so this also works for a node that
        // resolves before the controller entered the tree. The top owner is the case scene even if
        // the controller sits in a nested instanced scene.
        private void CaptureHomeScene()
        {
            if (_homeScene != null) return;
            for (Node owner = Owner; owner != null; owner = owner.Owner) _homeScene = owner;
            _homeScene ??= GetParent();
        }

        private bool IsSharedFromAnotherScene(Node from)
        {
            CaptureHomeScene();
            if (_homeScene == null || !IsInstanceValid(_homeScene)) return true;
            return _homeScene != from && !_homeScene.IsAncestorOf(from);
        }

        private static void WarnUnwired(Node from)
        {
            string path = from.IsInsideTree() ? from.GetPath().ToString() : from.Name.ToString();
            if (!s_warnedUnwired.Add(path)) return;
            UnwiredWarnings++;
            GD.PushWarning($"[CaseController] '{path}' ({from.GetType().Name}) has no CaseController wired; " +
                           "falling back to the running case. Wire its CaseController export in the scene.");
        }
    }
}
