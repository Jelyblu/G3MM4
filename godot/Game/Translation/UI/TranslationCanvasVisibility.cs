using System;
using Godot;
using G3MM4.Game.Shared;
using G3MM4.Game.Shared.UI;
using G3MM4.Game.Speech.UI;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Owns show/hide for the translation UI. Hiding the CanvasLayer hides and
    /// unblocks everything at once. Showing it also re-shows the content tree,
    /// so a MainPanel left hidden in the scene cannot open the decoder empty; children whose
    /// visibility is driven by code (ResultPanel, *_Template, the waiting line) are left alone.
    /// </summary>
    public sealed class TranslationCanvasVisibility
    {
        private static readonly string[] SelfManagedChildren = { "ResultPanel" };

        private readonly CanvasLayer _layer;

        public TranslationCanvasVisibility(CanvasLayer layer) => _layer = layer;

        public bool IsVisible => _layer != null && _layer.Visible;

        /// <summary>True while the layer is shown and in the tree.</summary>
        public bool IsCanvasActive => IsVisible && _layer.IsInsideTree();

        public void SetVisible(bool visible)
        {
            if (_layer == null) return;
            _layer.Visible = visible;
            if (visible) RepairContentTree();
        }

        public void RepairContentTree()
        {
            if (_layer == null) return;
            foreach (Node child in NodeChildren.Of(_layer))
                ActivateBranch(child);
        }

        /// <summary>True when focus is in a text-input field: hotkeys should be ignored.</summary>
        public static bool IsTextInputFocused(Viewport viewport)
        {
            Control focused = viewport?.GuiGetFocusOwner();
            return focused is LineEdit || focused is TextEdit;
        }

        private static void ActivateBranch(Node node)
        {
            string name = node.Name;
            if (Array.IndexOf(SelfManagedChildren, name) >= 0) return;
            if (name.EndsWith("_Template", StringComparison.Ordinal)) return;
            // Tiles hide themselves while dragged, translate and listen buttons while not hovered or
            // not available, and the waiting line shows only while a request runs.
            if (node is WordTile || node is TranslatableTextButton || node is SpeakTextButton || node is ThinkingIndicator) return;
            if (node is CanvasItem item && !item.Visible) item.Visible = true;
            foreach (Node child in NodeChildren.Of(node))
                ActivateBranch(child);
        }
    }
}
