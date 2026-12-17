using System.Collections.Generic;
using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// The members of a group that nodes join themselves (<c>AddToGroup</c> in <c>_EnterTree</c>).
    /// Used where seeing every such node of the scene is the design, so the scene does not list
    /// them. The native array is disposed here, for the same reason as <see cref="NodeChildren"/>.
    /// </summary>
    public static class SceneGroup
    {
        public static List<T> Members<T>(SceneTree tree, StringName group) where T : class
        {
            var members = new List<T>();
            if (tree == null) return members;
            var nodes = tree.GetNodesInGroup(group);
            using var native = (Godot.Collections.Array)nodes;
            foreach (Node node in nodes)
                if (node is T match) members.Add(match);
            return members;
        }
    }
}
