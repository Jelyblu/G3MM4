using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Addons.MobileSim.Keyboard;
using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Diagnostics
{
    /// <summary>Key clicks through real mouse events, and the check helpers.</summary>
    public partial class MobileSimCheckDriver
    {
        private static readonly MobileKey Shift = new MobileKey(MobileKeyKind.Shift);
        private static readonly MobileKey Accent = new MobileKey(MobileKeyKind.Accent);
        private static readonly MobileKey Layer = new MobileKey(MobileKeyKind.Layer);
        private static readonly MobileKey Space = new MobileKey(MobileKeyKind.Space);
        private static readonly MobileKey Backspace = new MobileKey(MobileKeyKind.Backspace);
        private static readonly MobileKey Enter = new MobileKey(MobileKeyKind.Enter);
        private static readonly MobileKey Hide = new MobileKey(MobileKeyKind.Hide);

        private static MobileKey C(string text) => MobileKey.Char(text);

        private async Task Keys(params MobileKey[] keys)
        {
            foreach (var key in keys)
            {
                var button = _keyboard.FindKey(key.Kind, key.Text);
                if (button == null) { Check(false, $"no key '{key.Text}' ({key.Kind}) on the {_keyboard.State.Layer} layer"); return; }
                await ClickAt(Center(button));
            }
        }

        private async Task PressEscape()
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Escape, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Godot.Key.Escape, Pressed = false });
            await Frames(2);
        }

        private static Vector2 Center(Control control) => control.GetGlobalRect().GetCenter();

        /// <summary>A left click as the window would deliver it, so the GUI's own focus rules apply.</summary>
        private async Task ClickAt(Vector2 canvasPoint)
        {
            Vector2 window = GetViewport().GetScreenTransform() * canvasPoint;
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left,
                    Pressed = pressed,
                    ButtonMask = pressed ? MouseButtonMask.Left : 0,
                    Position = window,
                    GlobalPosition = window
                });
                await Frames(1);
            }
            await Frames(1);
        }

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "PASS" : "FAIL")} {what}");
            if (!condition) _ok = false;
            return condition;
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null || DisplayServer.GetName() == "headless") return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition, string what)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(StepTimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) return Check(false, $"timed out waiting for {what}");
                await Frames(1);
            }
            return true;
        }
    }
}
