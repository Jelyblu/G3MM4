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
        /// <summary>Space kept between the name and a long value, which is cut with "…" there.</summary>
        [Export] public float NameValueGap { get; set; } = 12f;

        public void Set(string name, string value)
        {
            if (NameLabel != null) NameLabel.Text = name;
            if (ValueLabel != null) ValueLabel.Text = value;
            LimitValueToFreeSpace();
        }

        // Deliberate fix: Unity drew a long value ("case02_ecos_en_la_carne") over the name.
        private void LimitValueToFreeSpace()
        {
            if (NameLabel == null || ValueLabel == null) return;
            var font = NameLabel.GetThemeFont("font");
            if (font == null) return;
            float nameWidth = font.GetStringSize(NameLabel.Text ?? "", HorizontalAlignment.Left, -1,
                NameLabel.GetThemeFontSize("font_size")).X;
            ValueLabel.OffsetLeft = NameLabel.OffsetLeft + Mathf.Ceil(nameWidth) + NameValueGap;
        }
    }
}
