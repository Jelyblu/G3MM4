using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.ModelDownload.Data;
using G3MM4.Game.ModelDownload.UI;
using G3MM4.ModelDownload;
using Godot;

namespace G3MM4.Game.ModelDownload.Diagnostics
{
    /// <summary>
    /// Drives Scenes/Test/ModelDownloadCheck.tscn: the download panel forced on the desktop, first
    /// with the real config (confirm screen, gate, no space), then against the local server of
    /// Tools/model_download_test_server.py: redirect + dropped connection, app killed mid-way and
    /// relaunched, pause and relaunch, a server ignoring Range, and a wrong hash.
    /// User args: --server=http://127.0.0.1:PORT --size=N --sha=HEX --log=/abs (the server's log),
    /// --quit-when-done, --shots-dir=/abs. With --hf-check=/abs/out.bin it only reads 3 MB of the
    /// real model from byte 1 000 000 through Godot's HTTPClient and writes them there.
    /// </summary>
    public partial class ModelDownloadCheckDriver : Node
    {
        private const string Tag = "[ModelDownloadCheck]";

        [Export] public ModelDownloadPanel Panel { get; set; }
        [Export] public PackedScene PanelScene { get; set; }
        [Export] public float CaseTimeoutSeconds { get; set; } = 90f;

        private string _server, _sha, _log;
        private long _size;
        private ModelDownloadConfig _real;

        public override async void _Ready()
        {
            bool ok = false;
            try
            {
                string hf = Arg("--hf-check=");
                ok = hf != null ? await Task.Run(() => HuggingFaceRangeCheck(hf)) : await Run();
            }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            Cleanup();
            GD.Print(ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (OS.GetCmdlineUserArgs().Contains("--quit-when-done") && IsInstanceValid(this)) GetTree().Quit(ok ? 0 : 1);
        }

        private async Task<bool> Run()
        {
            _server = Arg("--server=");
            _sha = Arg("--sha=");
            _log = Arg("--log=");
            long.TryParse(Arg("--size="), out _size);
            if (!Check(Panel != null && _server != null && _sha != null && _log != null && _size > 0,
                "args --server, --size, --sha, --log and a wired Panel")) return false;
            _real = Panel.Config;
            Cleanup();
            return await ConfirmAndGate()
                && await NoSpace()
                && await RedirectAndDrop()
                && await KilledAndRelaunched()
                && await PausedAndRelaunched()
                && await ServerIgnoresRange()
                && await WrongHash();
        }

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            return condition;
        }

        private static string Arg(string prefix) =>
            OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(prefix))?.Substring(prefix.Length);

        // The server drops each key's first request once per its lifetime, so keys are unique per run.
        private readonly string _run = Guid.NewGuid().ToString("N").Substring(0, 8);

        private ModelDownloadConfig Local(string path, string sha = null) =>
            _real.With(_server + path.Replace("key=", "key=" + _run), _size, sha ?? _sha, "Models/check.bin");

        private void Use(ModelDownloadConfig config)
        {
            Panel.Config = config;
            DeleteAll(new ModelFiles(ModelStorage.BaseDir(Panel.DesktopDir), config.RelativePath));
            Panel.Launch();
        }

        private static void DeleteAll(ModelFiles files)
        {
            files.DeletePartial();
            if (File.Exists(files.FinalPath)) File.Delete(files.FinalPath);
        }

        private bool Installed(string what)
        {
            var files = Panel.Files;
            return Check(Panel.Screen == ModelDownloadScreen.Done, $"{what}: Done screen")
                & Check(new FileInfo(files.FinalPath).Length == _size, $"{what}: final file has the pinned size")
                & Check(!files.HasPartial, $"{what}: no .part left");
        }

        // A Range request from a non-zero offset for this path, in the server's log.
        private bool ResumedWithRange(string path) =>
            File.ReadLines(_log).Any(l => l.StartsWith(path + " range=bytes=") && !l.EndsWith("range=bytes=0-"));

        private void Cleanup()
        {
            if (Panel == null || !IsInstanceValid(Panel)) return;
            string dir = ProjectSettings.GlobalizePath(Panel.DesktopDir);
            if (Panel.IsRunning) return;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private async Task<bool> WaitUntil(Func<bool> condition, string what)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(CaseTimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) return Check(false, $"timed out waiting for {what}");
                await Frames(1);
            }
            return true;
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task Shot(string name)
        {
            string dir = Arg("--shots-dir=");
            if (dir == null) return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }
    }
}
