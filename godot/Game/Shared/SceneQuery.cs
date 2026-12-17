using System.Collections.Generic;
using Godot;

namespace G3MM4.Game.Shared
{
    /// <summary>
    /// Tree-wide lookups that stand in for Unity's FindFirstObjectByType /
    /// FindObjectsByType (inactive objects included: Godot keeps hidden nodes in the tree).
    /// For fallbacks only; prefer exported references wired in the scene.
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

        public static List<T> FindAll<T>(SceneTree tree) where T : class
        {
            var results = new List<T>();
            if (tree?.Root != null) Collect(tree.Root, results);
            return results;
        }

        private static void Collect<T>(Node node, List<T> into) where T : class
        {
            if (node is T match) into.Add(match);
            foreach (var child in NodeChildren.Of(node)) Collect(child, into);
        }
    }
}
