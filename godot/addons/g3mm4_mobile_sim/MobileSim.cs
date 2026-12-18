using System;
using System.Linq;
using G3MM4.Addons.MobileSim.Keyboard;
using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim
{
    /// <summary>
    /// Autoload that makes a desktop run behave like the phone: the mouse acts as a finger and
    /// editing a text field raises an on-screen keyboard over the bottom of the game, which is not
    /// resized (as Godot on Android), so a field the keyboard covers shows up as the real problem.
    /// Inert unless turned on (Project > Tools menu or <c>-- --mobile-sim</c>), and always inert
    /// on a phone and headless: the keyboard scene is only loaded once it is active.
    /// </summary>
    public partial class MobileSim : Node
    {
        private static MobileSim s_instance;

        [Export(PropertyHint.File, "*.tscn")]
        public string KeyboardScenePath { get; set; } = "res://addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.tscn";

        /// <summary>Height the simulated keyboard covers, in viewport units (0 while hidden). Stands in for DisplayServer.VirtualKeyboardGetHeight.</summary>
        public static float KeyboardHeight { get; private set; }

        public static event Action<float> KeyboardHeightChanged;

        /// <summary>For Diagnostics/ drivers only.</summary>
        public static MobileSim RunningForDiagnostics => s_instance;

        public MobileKeyboard Keyboard { get; private set; }
        public bool IsActive => Keyboard != null;

        public override void _EnterTree() => s_instance = this;

        public override void _ExitTree()
        {
            Deactivate();
            if (s_instance == this) s_instance = null;
        }

        public override void _Ready()
        {
            bool isMobile = OS.HasFeature("mobile") || OS.HasFeature("android") || OS.HasFeature("ios");
            bool headless = DisplayServer.GetName() == "headless";
            bool flag = OS.GetCmdlineUserArgs().Contains(MobileSimGate.CommandLineFlag);
            // The settings file is only read where the simulator could run at all.
            if (!isMobile && !headless && MobileSimGate.ShouldRun(MobileSimSettings.IsEnabled(), flag, false, false))
                Activate();
        }

        /// <summary>Turns the simulator on in a headless check, where <see cref="_Ready"/> leaves it off.</summary>
        public void ActivateForDiagnostics() => Activate();

        private void Activate()
        {
            if (IsActive) return;
            var scene = GD.Load<PackedScene>(KeyboardScenePath);
            if (scene == null) { GD.PushError($"[MobileSim] Cannot load {KeyboardScenePath}"); return; }
            Keyboard = scene.Instantiate<MobileKeyboard>();
            AddChild(Keyboard);
            Keyboard.HideRequested += OnHideRequested;
            Keyboard.ShownChanged += OnKeyboardShownChanged;
            GetViewport().GuiFocusChanged += OnGuiFocusChanged;
            Input.EmulateTouchFromMouse = true;
            GD.Print("[MobileSim] Active: mouse as touch, on-screen keyboard on text fields.");
        }

        private void Deactivate()
        {
            if (!IsActive) return;
            Untrack();
            GetViewport().GuiFocusChanged -= OnGuiFocusChanged;
            Keyboard.HideRequested -= OnHideRequested;
            Keyboard.ShownChanged -= OnKeyboardShownChanged;
            Keyboard = null;
            SetKeyboardHeight(0f);
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!IsActive || !Keyboard.IsShown || !@event.IsActionPressed("ui_cancel")) return;
            GetViewport().SetInputAsHandled();
            OnHideRequested();
        }

        private void OnKeyboardShownChanged(bool shown) => SetKeyboardHeight(shown ? Keyboard.CoveredHeight : 0f);

        private static void SetKeyboardHeight(float height)
        {
            if (Mathf.IsEqualApprox(height, KeyboardHeight)) return;
            KeyboardHeight = height;
            KeyboardHeightChanged?.Invoke(height);
        }
    }
}
