using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// A Label that shrinks its font between <see cref="MaxFontSize"/> and <see cref="MinFontSize"/>
    /// until the wrapped text fits its height, or, without wrapping, until each line also fits its
    /// width: TextMeshPro's "Auto Size", which Godot's Label lacks. Without wrapping, set
    /// <c>clip_text</c> or an overrun behaviour so the text width stops driving the label's size.
    /// Re-fits whenever the text or the size changes, so streamed text keeps fitting as it grows.
    /// </summary>
    [Tool]
    [GlobalClass]
    public partial class AutoSizeLabel : Label
    {
        [Export] public int MinFontSize { get; set; } = 12;
        [Export] public int MaxFontSize { get; set; } = 24;

        private string _fittedText;
        private Vector2 _fittedSize;

        public override void _EnterTree() => Resized += Refit;

        public override void _ExitTree() => Resized -= Refit;

        public override void _Ready() => Refit();

        public override void _Process(double delta)
        {
            if (Text != _fittedText) Refit();
        }

        private void Refit()
        {
            _fittedText = Text;
            _fittedSize = Size;
            int size = Mathf.Max(MinFontSize, MaxFontSize);
            AddThemeFontSizeOverride("font_size", size);
            while (size > MinFontSize && !Fits(size))
            {
                size--;
                AddThemeFontSizeOverride("font_size", size);
            }
        }

        private bool Fits(int fontSize)
        {
            if (AutowrapMode == TextServer.AutowrapMode.Off && _fittedSize.X > 0f)
            {
                float room = _fittedSize.X - GetThemeStylebox("normal").GetMinimumSize().X;
                float width = GetThemeFont("font").GetMultilineStringSize(Text, HorizontalAlignment, -1f, fontSize).X;
                if (width > room) return false;
            }
            if (_fittedSize.Y <= 0f) return true;
            int lines = GetLineCount();
            float height = lines * GetLineHeight() + Mathf.Max(0, lines - 1) * GetThemeConstant("line_spacing");
            return height <= _fittedSize.Y;
        }
    }
}
