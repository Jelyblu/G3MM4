using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// A Label that shrinks its font between <see cref="MaxFontSize"/> and <see cref="MinFontSize"/>
    /// until the wrapped text fits its height: TextMeshPro's "Auto Size", which Godot's Label lacks.
    /// Re-fits whenever the text or the size changes, so streamed text keeps fitting as it grows.
    /// </summary>
    [Tool]
    [GlobalClass]
    public partial class AutoSizeLabel : Label
    {
        [Export] public int MinFontSize { get; set; } = 12;
        [Export] public int MaxFontSize { get; set; } = 24;
        /// <summary>Also shrink until a single unwrapped line fits the width, as TMP's auto size does
        /// before its ellipsis (case card titles). Off by default: wrapped labels only fit the height.</summary>
        [Export] public bool FitWidth { get; set; }

        private string _fittedText;
        private Vector2 _fittedSize;
        private bool _fitting;

        public override void _EnterTree() => Resized += Refit;

        public override void _ExitTree() => Resized -= Refit;

        public override void _Ready() => Refit();

        public override void _Process(double delta)
        {
            if (Text != _fittedText) Refit();
        }

        private void Refit()
        {
            // A font size change can resize the label (its minimum height grows), which calls back here.
            if (_fitting) return;
            _fitting = true;
            try { FitNow(); }
            finally { _fitting = false; }
        }

        private void FitNow()
        {
            _fittedText = Text;
            _fittedSize = Size;
            int size = Mathf.Max(MinFontSize, MaxFontSize);
            AddThemeFontSizeOverride("font_size", size);
            while (size > MinFontSize && !Fits())
            {
                size--;
                AddThemeFontSizeOverride("font_size", size);
            }
        }

        private bool Fits()
        {
            if (FitWidth && AutowrapMode == TextServer.AutowrapMode.Off && _fittedSize.X > 0f)
            {
                var font = GetThemeFont("font");
                int fontSize = GetThemeFontSize("font_size");
                if (font != null && font.GetStringSize(Text, HorizontalAlignment.Left, -1, fontSize).X > _fittedSize.X)
                    return false;
            }
            if (_fittedSize.Y <= 0f) return true;
            int lines = GetLineCount();
            float height = lines * GetLineHeight() + Mathf.Max(0, lines - 1) * GetThemeConstant("line_spacing");
            return height <= _fittedSize.Y;
        }
    }
}
