using System.Collections.Generic;
using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Checks an exported reference a scene must wire. Nodes no longer search the tree for their
    /// collaborators, so a missing wire would otherwise do nothing silently: it warns once per node
    /// and export instead. See "Dependencias explícitas" in documentacion/Systems/cases.md.
    /// </summary>
    public static class RequiredWire
    {
        private static readonly HashSet<string> s_warned = new();

        /// <summary>Missing-wire warnings so far; the flow tests assert it stays 0.</summary>
        public static int Warnings { get; private set; }

        /// <summary>True when <paramref name="value"/> is a live object; otherwise warns once and returns false.</summary>
        public static bool Check(Node owner, GodotObject value, string exportName)
        {
            if (value != null && GodotObject.IsInstanceValid(value)) return true;
            Warn(owner, exportName, value != null);
            return false;
        }

        public static void Warn(Node owner, string exportName, bool targetFreed = false)
        {
            string path = owner == null ? "?" : owner.IsInsideTree() ? owner.GetPath().ToString() : owner.Name.ToString();
            if (!s_warned.Add(path + "|" + exportName)) return;
            Warnings++;
            GD.PushWarning(targetFreed
                ? $"[{owner?.GetType().Name}] '{path}': its {exportName} was wired to a node that has been freed."
                : $"[{owner?.GetType().Name}] '{path}' has no {exportName} wired. Wire its {exportName} export in the scene.");
        }
    }
}
