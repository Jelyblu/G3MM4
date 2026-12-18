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

        /// <summary>
        /// The menu's setting needs the editor binary (feature "editor": any run of it, from the
        /// editor or the shell), so a desktop export never loads the keyboard scene on its own;
        /// --mobile-sim still turns it on in any desktop run.
        /// </summary>
        public override void _Ready()
        {
            bool isMobile = OS.HasFeature("mobile") || OS.HasFeature("android") || OS.HasFeature("ios");
            bool headless = DisplayServer.GetName() == "headless";
            if (isMobile || headless) return;
            bool flag = OS.GetCmdlineUserArgs().Contains(MobileSimGate.CommandLineFlag);
            bool editorRun = OS.HasFeature("editor");
            // The settings file is only read where it can count.
            bool setting = editorRun && MobileSimSettings.IsEnabled();
            string scene = MobileSimGate.LaunchedScene(OS.GetCmdlineArgs(),
                ProjectSettings.GetSetting("application/run/main_scene").AsString(), ToResPath);
            if (MobileSimGate.ShouldRun(setting, flag, isMobile, headless, editorRun, scene)) Activate();
        }

        /// <summary>uid:// and relative scene paths as res://, so the test/tool scene check sees them.</summary>
        private static string ToResPath(string path)
        {
            if (path.StartsWith("uid://"))
            {
                long id = ResourceUid.TextToId(path);
                return ResourceUid.HasId(id) ? ResourceUid.GetIdPath(id) : path;
            }
            if (path.StartsWith("res://")) return path;
            return System.IO.Path.IsPathRooted(path) ? ProjectSettings.LocalizePath(path) : "res://" + path.TrimStart('.', '/');
        }

        /// <summary>Turns the simulator on in a headless check, where <see cref="_Ready"/> leaves it off.</summary>
        public void ActivateForDiagnostics() => Activate();

        private bool _touchEmulationBefore;

        private void Activate()
        {
            if (IsActive) return;
            var scene = GD.Load<PackedScene>(KeyboardScenePath);
            if (scene == null) { GD.PushError($"[MobileSim] Cannot load {KeyboardScenePath}"); return; }
            Keyboard = scene.Instantiate<MobileKeyboard>();
            AddChild(Keyboard);
            Keyboard.HideRequested += OnHideRequested;
            Keyboard.CoveredHeightChanged += SetKeyboardHeight;
            GetViewport().GuiFocusChanged += OnGuiFocusChanged;
            _touchEmulationBefore = Input.EmulateTouchFromMouse;
            Input.EmulateTouchFromMouse = true;
        }

        private void Deactivate()
        {
            if (!IsActive) return;
            Untrack();
            GetViewport().GuiFocusChanged -= OnGuiFocusChanged;
            Keyboard.HideRequested -= OnHideRequested;
            Keyboard.CoveredHeightChanged -= SetKeyboardHeight;
            if (IsInstanceValid(Keyboard)) Keyboard.QueueFree();
            Keyboard = null;
            Input.EmulateTouchFromMouse = _touchEmulationBefore;
            SetKeyboardHeight(0f);
        }

        // _Input, not _UnhandledInput: a focused TextEdit takes Escape in its GUI input, which runs
        // after every _Input. Scene nodes' _Input still run before this autoload's (the tree is
        // walked from the last child of the root), so a scene that handles ui_cancel there wins.
        public override void _Input(InputEvent @event)
        {
            if (!IsActive || !Keyboard.IsShown || !@event.IsActionPressed("ui_cancel")) return;
            GetViewport().SetInputAsHandled();
            OnHideRequested();
        }

        private static void SetKeyboardHeight(float height)
        {
            if (Mathf.IsEqualApprox(height, KeyboardHeight)) return;
            KeyboardHeight = height;
            KeyboardHeightChanged?.Invoke(height);
            G3MM4.Game.Shared.UI.OnScreenKeyboard.ReportSimulated(height);
        }
    }
}
