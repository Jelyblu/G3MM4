using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Addons.MobileSim.Keyboard;
using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Diagnostics
{
    /// <summary>
    /// Drives Scenes/Test/MobileSimCheck.tscn: turns the simulator on (also headless), focuses a
    /// LineEdit and a TextEdit, and clicks keys with real mouse events to check the text typed
    /// (shift, caps lock, ñ, accents, ?123, backspace), that the clicks never take the field's
    /// focus, and every way the keyboard shows and hides. With --game-fields it then opens the
    /// interrogation and the communicator of Case01Test and reports whether the keyboard covers
    /// their input fields (save slot 95). Args: --quit-when-done, --game-fields, --shots-dir=/abs (windowed only).
    /// </summary>
    public partial class MobileSimCheckDriver : Node
    {
        private const string Tag = "[MobileSimCheck]";

        [Export] public LineEdit NameField { get; set; }
        [Export] public TextEdit NotesField { get; set; }
        [Export] public float StepTimeoutSeconds { get; set; } = 20f;

        private bool _ok = true;
        private MobileKeyboard _keyboard;

        public override async void _Ready()
        {
            bool ok = false;
            try { ok = await Run(); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            GD.Print(ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (!IsInstanceValid(this)) return;
            // Let the last button click sound end: a playback alive at exit shows as a leak.
            await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            if (OS.GetCmdlineUserArgs().Contains("--quit-when-done") && IsInstanceValid(this)) GetTree().Quit(ok ? 0 : 1);
        }

        private async Task<bool> Run()
        {
            await Frames(2);
            var sim = MobileSim.RunningForDiagnostics;
            if (!Check(sim != null, "the MobileSim autoload exists")) return false;
            if (DisplayServer.GetName() == "headless")
                Check(!sim.IsActive, "headless: the simulator stays off until a check turns it on");
            sim.ActivateForDiagnostics();
            _keyboard = sim.Keyboard;
            if (!Check(_keyboard != null && Input.EmulateTouchFromMouse, "active: keyboard loaded, mouse emulates touch")) return false;
            Check(!_keyboard.IsShown && MobileSim.KeyboardHeight == 0f, "the keyboard starts hidden");

            int heightEvents = 0;
            Action<float> onHeight = _ => heightEvents++;
            MobileSim.KeyboardHeightChanged += onHeight;
            try
            {
                return await TypeInLineEdit() && await ShowAndHide() && await TypeInTextEdit()
                    && Check(heightEvents >= 2, $"KeyboardHeightChanged fired on show and hide ({heightEvents})")
                    && (!OS.GetCmdlineUserArgs().Contains("--game-fields") || await GameFields())
                    && _ok;
            }
            finally { MobileSim.KeyboardHeightChanged -= onHeight; }
        }

        private async Task<bool> TypeInLineEdit()
        {
            int changes = 0;
            string submitted = null;
            LineEdit.TextChangedEventHandler onChanged = _ => changes++;
            LineEdit.TextSubmittedEventHandler onSubmitted = t => submitted = t;
            NameField.TextChanged += onChanged;
            NameField.TextSubmitted += onSubmitted;
            try
            {
                NameField.GrabFocus();
                await Frames(2);
                GD.Print($"{Tag} after GrabFocus the LineEdit is editing: {NameField.IsEditing()}");
                if (!Check(_keyboard.IsShown, "focusing a LineEdit raises the keyboard")) return false;
                float expected = GetViewport().GetVisibleRect().Size.Y * _keyboard.HeightFraction;
                Check(Mathf.Abs(MobileSim.KeyboardHeight - expected) < 2f, $"KeyboardHeight is {_keyboard.HeightFraction:P0} of the screen ({MobileSim.KeyboardHeight:0})");
                await Shot("mobile_sim_lineedit.png");

                await Keys(Shift, C("h"), C("o"), C("l"), C("a"), Space, C("s"), C("e"), C("ñ"), C("o"), C("r"));
                await Keys(C("x"), Backspace);
                if (!Check(NameField.Text == "Hola señor", $"shift once, ñ and backspace: '{NameField.Text}'")) return false;
                await Keys(Space, Layer, C("¿"), Layer, C("q"), C("u"), Accent, C("e"), Layer, C("?"), Layer, Space);
                if (!Check(NameField.Text == "Hola señor ¿qué? ", $"?123 layer and accent: '{NameField.Text}'")) return false;
                await Keys(Accent, Accent, C("u"), Backspace);
                await Keys(Shift, Shift, C("o"), C("k"), Shift);
                Check(_keyboard.State.Shift == MobileShiftMode.Off, "a third shift tap unlocks caps");
                await Keys(C("s"));
                if (!Check(NameField.Text == "Hola señor ¿qué? OKs", $"caps lock by double tap: '{NameField.Text}'")) return false;
                Check(changes == NameField.Text.Length + 4, $"every key reached the field as input (text_changed x{changes})");
                Check(NameField.CaretColumn == NameField.Text.Length, "the caret follows the typing");
                Check(NameField.HasFocus(), "clicking keys never takes the field's focus");
                await Shot("mobile_sim_typed.png");

                await Keys(Enter);
                if (!Check(submitted == NameField.Text, "Enter submits the LineEdit")) return false;
                return Check(!_keyboard.IsShown && MobileSim.KeyboardHeight == 0f, "and the keyboard goes down after submitting");
            }
            finally
            {
                NameField.TextChanged -= onChanged;
                NameField.TextSubmitted -= onSubmitted;
            }
        }

        private async Task<bool> ShowAndHide()
        {
            await ClickAt(Center(NameField));
            if (!Check(_keyboard.IsShown, "a tap on the field raises the keyboard again")) return false;
            await Keys(Hide);
            if (!Check(!_keyboard.IsShown, "the hide key lowers it")) return false;
            await ClickAt(Center(NameField));
            Check(_keyboard.IsShown, "a tap brings it back");
            await PressEscape();
            if (!Check(!_keyboard.IsShown, "ui_cancel (Escape) lowers it")) return false;
            await ClickAt(Center(NameField));
            GetViewport().GuiReleaseFocus();
            await Frames(2);
            return Check(!_keyboard.IsShown, "losing focus lowers it");
        }

        private async Task<bool> TypeInTextEdit()
        {
            NotesField.GrabFocus();
            await Frames(2);
            if (!Check(_keyboard.IsShown, "focusing a TextEdit raises the keyboard")) return false;
            await Keys(Shift, C("a"), Enter, C("b"));
            if (!Check(NotesField.Text == "A\nb", $"Enter is a new line in a TextEdit: '{NotesField.Text.Replace("\n", "\\n")}'")) return false;
            Check(_keyboard.IsShown, "and the keyboard stays up");
            await PressEscape();
            Check(!_keyboard.IsShown && NotesField.HasFocus(), "Escape in a TextEdit lowers the keyboard and keeps the field");
            await ClickAt(Center(NotesField));
            int drops = 0;
            Action<float> onHeight = h => { if (h == 0f) drops++; };
            MobileSim.KeyboardHeightChanged += onHeight;
            NameField.GrabFocus();
            await Frames(2);
            MobileSim.KeyboardHeightChanged -= onHeight;
            Check(_keyboard.IsShown && drops == 0, $"moving to another field keeps it up without a height bounce ({drops} drops)");
            NameField.Editable = false;
            GetViewport().GuiReleaseFocus();
            NameField.GrabFocus();
            await Frames(2);
            Check(!_keyboard.IsShown, "a read-only field gets no keyboard");
            NameField.Editable = true;
            GetViewport().GuiReleaseFocus();
            await Frames(2);
            return _ok;
        }
    }
}
