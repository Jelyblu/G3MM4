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
    }
}
