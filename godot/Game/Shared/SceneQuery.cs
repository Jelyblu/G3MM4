using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Tree-wide lookup that stands in for Unity's FindFirstObjectByType. Only
    /// <c>CaseController.Resolve</c> uses it, for its designed fallback; every other node gets its
    /// collaborators wired as exports (<see cref="RequiredWire"/>) or joins a group (<see cref="SceneGroup"/>).
    /// </summary>
    public static class SceneQuery
    {
        public static T FindFirst<T>(SceneTree tree) where T : class
        {
            return tree?.Root == null ? null : FindFirstUnder<T>(tree.Root);
        }

        public static T FindFirstUnder<T>(Node node) where T : class
        {
            if (node == null) return null;
            if (node is T match) return match;
            foreach (var child in NodeChildren.Of(node))
            {
                var found = FindFirstUnder<T>(child);
                if (found != null) return found;
            }
            return null;
        }
    }
}
