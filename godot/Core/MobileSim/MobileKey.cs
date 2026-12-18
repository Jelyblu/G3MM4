namespace G3MM4.MobileSim
{
    public enum MobileKeyKind { Character, Space, Backspace, Enter, Shift, Layer, Accent, Hide }

    public enum MobileKeyboardLayer { Letters, Symbols }

    public enum MobileShiftMode { Off, Once, Locked }

    public enum MobileAccentMode { None, Acute, Diaeresis }

    /// <summary>One key of a layout row: what it is, its character (for <see cref="MobileKeyKind.Character"/>) and its relative width.</summary>
    public readonly struct MobileKey
    {
        public MobileKey(MobileKeyKind kind, string text = "", float width = 1f)
        {
            Kind = kind;
            Text = text ?? "";
            Width = width;
        }

        public MobileKeyKind Kind { get; }
        public string Text { get; }
        public float Width { get; }

        public static MobileKey Char(string text) => new MobileKey(MobileKeyKind.Character, text);
    }

    public enum MobileKeyOutputKind { None, Text, Backspace, Enter, Hide }

    /// <summary>What pressing a key sends to the focused text field.</summary>
    public readonly struct MobileKeyOutput
    {
        public MobileKeyOutput(MobileKeyOutputKind kind, string text = "")
        {
            Kind = kind;
            Text = text ?? "";
        }

        public MobileKeyOutputKind Kind { get; }
        public string Text { get; }

        public static readonly MobileKeyOutput Nothing = new MobileKeyOutput(MobileKeyOutputKind.None);
        public static MobileKeyOutput Typed(string text) => new MobileKeyOutput(MobileKeyOutputKind.Text, text);
        public override string ToString() => Kind == MobileKeyOutputKind.Text ? $"Text '{Text}'" : Kind.ToString();
    }
}
