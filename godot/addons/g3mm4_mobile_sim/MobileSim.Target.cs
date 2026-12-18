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
            if (!WantsKeyboard(focused)) { HideUnlessRefocused(); return; }
            _target = focused;
            _target.FocusExited += OnTargetFocusExited;
            _target.TreeExiting += OnTargetFocusExited;
            _target.GuiInput += OnTargetGuiInput;
            if (_target is LineEdit line) line.EditingToggled += OnTargetEditingToggled;
            if (ShowsOnFocus(_target)) Show();
            else HideUnlessRefocused();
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
            HideUnlessRefocused();
        }

        private void OnTargetEditingToggled(bool editing)
        {
            if (editing) Show();
            else HideUnlessRefocused();
        }

        private bool _hidePending;

        private void Show()
        {
            _hidePending = false;
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(true);
        }

        /// <summary>
        /// Waits until the end of the frame: moving from one field to another first takes focus
        /// from the old one, and hiding right away would drop the keyboard (and report height 0)
        /// only to raise it again for the new field.
        /// </summary>
        private void HideUnlessRefocused()
        {
            if (_hidePending) return;
            _hidePending = true;
            CallDeferred(MethodName.ApplyPendingHide);
        }

        private void ApplyPendingHide()
        {
            if (!_hidePending) return;
            _hidePending = false;
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(false);
        }

        private void OnTargetGuiInput(InputEvent @event)
        {
            bool tap = @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                       || @event is InputEventScreenTouch { Pressed: true };
            if (tap) Show();
        }

        private void OnHideRequested()
        {
            _hidePending = false;
            if (_target is LineEdit line && IsInstanceValid(line) && line.IsEditing()) line.Unedit();
            if (IsInstanceValid(Keyboard)) Keyboard.SetShown(false);
        }
    }
}
