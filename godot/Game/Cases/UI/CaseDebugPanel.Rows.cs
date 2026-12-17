using System;
using G3MM4.Cases;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>Row building of the debug panel, kept apart from its case wiring.</summary>
    public partial class CaseDebugPanel
    {
        private static void ClearRows(Container rows)
        {
            foreach (var child in NodeChildren.Of(rows))
            {
                rows.RemoveChild(child);
                child.QueueFree();
            }
        }

        private void AddRow(Container rows, bool done, string text, string action, Action onPressed,
            bool alwaysEnabled = false)
        {
            if (RowScene == null) return;
            var row = RowScene.Instantiate<Control>();
            rows.AddChild(row);
            row.GetNode<Label>("Check").Text = done ? "[x]" : "[ ]";
            row.GetNode<Label>("Text").Text = text;
            var button = row.GetNode<Button>("Action");
            button.Text = action;
            button.Disabled = done && !alwaysEnabled;
            button.Pressed += () => onPressed();
        }
    }
}
