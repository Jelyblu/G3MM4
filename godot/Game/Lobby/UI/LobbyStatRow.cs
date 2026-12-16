using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// One line of the Lobby stats: name on the left, value on the right. Unity did it with one TMP
    /// label and a zero-height line break; here they are two labels on the same row.
    /// </summary>
    [GlobalClass]
    public partial class LobbyStatRow : Control
    {
        [Export] public Label NameLabel { get; set; }
        [Export] public Label ValueLabel { get; set; }

        public void Set(string name, string value)
        {
            if (NameLabel != null) NameLabel.Text = name;
            if (ValueLabel != null) ValueLabel.Text = value;
        }
    }
}
