using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Snapshot of a node's children without <see cref="Node.GetChildren"/>. That call returns a
    /// Godot.Collections.Array whose native side is only released by its finalizer when nobody
    /// disposes it; tree walks every frame pile those up, and a finalizer that runs after the
    /// engine shut down crashes the process at exit (see documentacion/Systems/cases.md).
    /// A copy, so callers may remove or free children while looping.
    /// </summary>
    public static class NodeChildren
    {
        public static Node[] Of(Node node)
        {
            if (node == null) return System.Array.Empty<Node>();
            var children = new Node[node.GetChildCount()];
            for (int i = 0; i < children.Length; i++) children[i] = node.GetChild(i);
            return children;
        }
    }
}
