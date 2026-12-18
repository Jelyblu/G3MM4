using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Keyboard
{
    /// <summary>
    /// Rows of the on-screen keyboard, one string per row: keys separated by spaces, special keys
    /// in braces with an optional relative width (<c>{shift:1.5}</c>; the full list is in
    /// MobileKeyboardLayoutParser). Letters are written lower case: shift capitalizes them.
    /// </summary>
    [GlobalClass]
    public partial class MobileKeyboardLayout : Resource
    {
        [Export] public string[] LetterRows { get; set; } = System.Array.Empty<string>();
        [Export] public string[] SymbolRows { get; set; } = System.Array.Empty<string>();

        [ExportGroup("Key labels")]
        [Export] public string SpaceLabel { get; set; } = "";
        [Export] public string BackspaceLabel { get; set; } = "";
        [Export] public string EnterLabel { get; set; } = "";
        [Export] public string ShiftLabel { get; set; } = "";
        [Export] public string ShiftLockedLabel { get; set; } = "";
        [Export] public string ToSymbolsLabel { get; set; } = "";
        [Export] public string ToLettersLabel { get; set; } = "";
        [Export] public string HideLabel { get; set; } = "";

        public MobileKeyLabels Labels() => new MobileKeyLabels
        {
            Space = SpaceLabel, Backspace = BackspaceLabel, Enter = EnterLabel, Shift = ShiftLabel,
            ShiftLocked = ShiftLockedLabel, ToSymbols = ToSymbolsLabel, ToLetters = ToLettersLabel, Hide = HideLabel
        };
    }
}
