using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// <see cref="AutoSizeLabel"/> for rich text: shrinks every font size of a RichTextLabel between
    /// <see cref="MaxFontSize"/> and <see cref="MinFontSize"/> until the wrapped text fits its height
    /// (TextMeshPro's "Auto Size" on a label that also needs tags such as italics).
    /// </summary>
    [Tool]
    [GlobalClass]
    public partial class AutoSizeRichText : RichTextLabel
    {
        private static readonly StringName[] SizeNames =
        {
            "normal_font_size", "italics_font_size", "bold_font_size", "bold_italics_font_size",
        };

        [Export] public int MinFontSize { get; set; } = 12;
        [Export] public int MaxFontSize { get; set; } = 24;

        private string _fittedText;
        private Vector2 _fittedSize;

        public override void _EnterTree() => Resized += Refit;

        public override void _ExitTree() => Resized -= Refit;

        public override void _Ready() => Refit();

        public override void _Process(double delta)
        {
            if (Text != _fittedText || Size != _fittedSize) Refit();
        }

        private void Refit()
        {
            _fittedText = Text;
            _fittedSize = Size;
            int size = Mathf.Max(MinFontSize, MaxFontSize);
            SetSizes(size);
            while (size > MinFontSize && _fittedSize.Y > 0f && GetContentHeight() > _fittedSize.Y)
                SetSizes(--size);
        }

        private void SetSizes(int size)
        {
            foreach (var name in SizeNames) AddThemeFontSizeOverride(name, size);
        }
    }
}
