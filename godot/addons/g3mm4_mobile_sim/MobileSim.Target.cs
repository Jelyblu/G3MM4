using Godot;

namespace G3MM4.Addons.MobileSim
{
    /// <summary>
    /// Follows the focused text field and decides when the keyboard is up, as Godot on Android
    /// does: on focus (when the field asks for it), while a LineEdit is being edited, and again on a
    /// tap on the field; down when focus leaves, a LineEdit stops editing (Enter submits) or the
    /// player hides it.
    /// </summary>
    public partial class MobileSim
    {
        private Control _target;

        private void OnGuiFocusChanged(Control focused)
        {
            if (focused == _target) return;
            Untrack();
            if (!WantsKeyboard(focused)) { Keyboard.SetShown(false); return; }
            _target = focused;
            _target.FocusExited += OnTargetFocusExited;
            _target.TreeExiting += OnTargetFocusExited;
            _target.GuiInput += OnTargetGuiInput;
            if (_target is LineEdit line) line.EditingToggled += OnTargetEditingToggled;
            Keyboard.SetShown(ShowsOnFocus(_target));
        }

        private void Untrack()
        {
            if (_target == null) return;
            if (IsInstanceValid(_target))
            {
                _target.FocusExited -= OnTargetFocusExited;
                _target.TreeExiting -= OnTargetFocusExited;
                _target.GuiInput -= OnTargetGuiInput;
                if (_target is LineEdit line) line.EditingToggled -= OnTargetEditingToggled;
            }
            _target = null;
        }

        private static bool WantsKeyboard(Control control) => control switch
        {
            LineEdit line => line.Editable && line.VirtualKeyboardEnabled,
            TextEdit text => text.Editable && text.VirtualKeyboardEnabled,
            _ => false
        };

        private static bool ShowsOnFocus(Control control) => control switch
        {
            LineEdit line => line.IsEditing() || line.VirtualKeyboardShowOnFocus,
            TextEdit text => text.VirtualKeyboardShowOnFocus,
            _ => false
        };

        private void OnTargetFocusExited()
        {
            Untrack();
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(false);
        }

        private void OnTargetEditingToggled(bool editing)
        {
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(editing);
        }

        private void OnTargetGuiInput(InputEvent @event)
        {
            bool tap = @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                       || @event is InputEventScreenTouch { Pressed: true };
            if (tap && IsInstanceValid(Keyboard)) Keyboard.SetShown(true);
        }

        private void OnHideRequested()
        {
            if (_target is LineEdit line && IsInstanceValid(line) && line.IsEditing()) line.Unedit();
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(false);
        }
    }
}
