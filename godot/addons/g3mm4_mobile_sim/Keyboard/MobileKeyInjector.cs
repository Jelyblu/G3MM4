using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Keyboard
{
    /// <summary>
    /// Sends key presses through Input, as a physical keyboard would, so the focused field runs its
    /// own handling (text_changed, text_submitted, caret, max length) instead of being written to.
    /// </summary>
    public static class MobileKeyInjector
    {
        public static void Send(MobileKeyOutput output)
        {
            switch (output.Kind)
            {
                case MobileKeyOutputKind.Text:
                    foreach (char c in output.Text) Stroke(MobileKeyCodes.ForCharacter(c), c);
                    break;
                case MobileKeyOutputKind.Backspace:
                    Stroke((long)Key.Backspace, 0);
                    break;
                case MobileKeyOutputKind.Enter:
                    Stroke((long)Key.Enter, 0);
                    break;
            }
        }

        private static void Stroke(long keycode, int unicode)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = (Key)keycode, Unicode = unicode, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = (Key)keycode, Pressed = false });
        }
    }
}
