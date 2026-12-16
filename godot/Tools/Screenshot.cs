using System.Linq;
using Godot;

namespace G3MM4.Tools
{
    /// <summary>
    /// Loads a scene, waits a few frames so layout and animations settle, saves the viewport
    /// as PNG and quits. Lets agents and the reviewer compare screens without a human.
    /// Args after "--": --scene=res://… --out=/abs.png [--frames=60]
    /// </summary>
    public partial class Screenshot : Node
    {
        private int _framesLeft = 60;
        private string _out = "user://screenshot.png";

        public override void _Ready()
        {
            var args = OS.GetCmdlineUserArgs();
            string Arg(string key) => args.FirstOrDefault(a => a.StartsWith(key + "="))?.Substring(key.Length + 1);
            _out = Arg("--out") ?? _out;
            if (int.TryParse(Arg("--frames"), out int f)) _framesLeft = f;
            var scenePath = Arg("--scene");
            if (scenePath == null) { GD.PushError("Screenshot: missing --scene=res://…"); GetTree().Quit(1); return; }
            var scene = GD.Load<PackedScene>(scenePath);
            if (scene == null) { GD.PushError($"Screenshot: cannot load {scenePath}"); GetTree().Quit(1); return; }
            AddChild(scene.Instantiate());
        }

        public override void _Process(double delta)
        {
            if (--_framesLeft > 0) return;
            var err = GetViewport().GetTexture().GetImage().SavePng(_out);
            GetTree().Quit(err == Error.Ok ? 0 : 1);
        }
    }
}
