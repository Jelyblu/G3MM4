using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// A Label that shrinks its font between <see cref="MaxFontSize"/> and <see cref="MinFontSize"/>
    /// until the wrapped text fits its height, or, without wrapping, until each line also fits its
    /// width: TextMeshPro's "Auto Size", which Godot's Label lacks. The width test needs
    /// <c>clip_text</c> or an overrun behaviour; otherwise the label grows to its text and always fits.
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
        private bool _refitting;

        public override void _EnterTree() => Resized += OnResized;

        public override void _ExitTree() => Resized -= OnResized;

        public override void _Ready() => Refit();

        public override void _Process(double delta)
        {
            if (Text != _fittedText) Refit();
        }

        // A font change can resize the label (its minimum size follows the font), which would
        // re-enter Refit from inside AddThemeFontSizeOverride.
        private void OnResized()
        {
            if (!_refitting) Refit();
        }

        private void Refit()
        {
            _refitting = true;
            _fittedText = Text;
            int size = Mathf.Max(MinFontSize, MaxFontSize);
            AddThemeFontSizeOverride("font_size", size);
            while (size > MinFontSize && !Fits(size))
            {
                size--;
                AddThemeFontSizeOverride("font_size", size);
            }
            _refitting = false;
        }

        // Measured against the live size: a label whose height follows its font (a container child
        // that shrinks to its minimum) grows with each trial size, as TMP's rect would not need to.
        private bool Fits(int fontSize)
        {
            Vector2 size = Size;
            bool widthIsFixed = ClipText || TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming;
            if (AutowrapMode == TextServer.AutowrapMode.Off && (widthIsFixed || FitWidth) && size.X > 1f)
            {
                float room = size.X - GetThemeStylebox("normal").GetMinimumSize().X;
                float width = GetThemeFont("font").GetMultilineStringSize(Text, HorizontalAlignment, -1f, fontSize).X;
                if (width > room) return false;
            }
            if (size.Y <= 0f) return true;
            int lines = GetLineCount();
            float height = lines * GetLineHeight() + Mathf.Max(0, lines - 1) * GetThemeConstant("line_spacing");
            return height <= size.Y;
        }
    }
}
