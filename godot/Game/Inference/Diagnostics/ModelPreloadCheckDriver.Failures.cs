using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Inference.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>Failure, timeout, crash marker and report steps of the preload check, plus helpers.</summary>
    public partial class ModelPreloadCheckDriver
    {
        private async Task<bool> FailureAndRetry()
        {
            _host.SharedCore().UnloadModel();
            _host.Preload();
            _llm.Finish("no GPU here");
            bool ok = await WaitUntil(() => _llm.Loads == 4, "the CPU attempt");
            _llm.Finish("model file is corrupt");
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Failed, "the failure");
            var status = Status();
            status.Refresh();
            ok &= Check(status.Visible && status.RetryButton.Visible, "the failure shows REINTENTAR");
            ok &= Check(status.StageLabel.Text.Contains("no se pudo") && status.DetailLabel.Text.Contains("model file is corrupt"),
                $"and the reason ('{status.StageLabel.Text}' / '{status.DetailLabel.Text.Replace('\n', ' ')}')");
            await Shot("lobby_failed.png");
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= await WaitUntil(() => _llm.Loads == 5, "REINTENTAR starts a new load");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready after REINTENTAR");
        }

        private async Task<bool> TimeoutAndRetry()
        {
            _host.SharedCore().UnloadModel();
            _host.TimeoutSeconds = 1.0;
            _host.Backend = AccelerationBackend.CPU;
            _host.Preload();
            bool ok = await WaitUntil(() => _host.Loader.Failure == OnDeviceLoadFailure.Timeout, "the timeout");
            var status = Status();
            status.Refresh();
            ok &= Check(status.RetryButton.Visible && status.StageLabel.Text.Contains("no respondió"), $"the timeout is on screen ('{status.StageLabel.Text}')");
            await Shot("lobby_timeout.png");
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= Check(_host.Loader.IsLoading && _llm.Loads == 6, "REINTENTAR waits for the running load instead of starting another");
            _host.TimeoutSeconds = 300;
            _host.Loader.Timeout = TimeSpan.FromMinutes(5);
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready && _llm.Loads == 6, "the late answer loads it");
        }

        private async Task<bool> GpuCrashMarker()
        {
            _host.SharedCore().UnloadModel();
            _host.Backend = AccelerationBackend.Auto;
            string dir = ProjectSettings.GlobalizePath(MarkerDir);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "gpu_pending"), "crashed");
            _host.Preload();
            bool ok = await WaitUntil(() => _llm.Loads == 7, "the load after a GPU crash");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.CPU && File.Exists(Path.Combine(dir, "gpu_blocked")),
                "a GPU load that never ended blocks GPU: the next load goes straight to CPU");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on CPU")
                & Check(!File.Exists(Path.Combine(dir, "gpu_pending")), "no GPU marker left after a CPU load");
        }

        private bool ReportAndCopy()
        {
            string report = LlmReport.Build(_host);
            bool ok = Check(report.StartsWith("G3MM4 ") && report.Contains("Device: ") && report.Contains("backend CPU"), "the report has its header");
            ok &= Check(report.Contains("-- [G3MM4 LLM] --") && report.Contains("ready on CPU") && report.Contains("OpenCL library not found"), "and the LLM lines");
            ok &= Check(report.Length <= LlmReport.MaxChars, $"and fits a message ({report.Length} chars)");
            Status().CopyButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (DisplayServer.GetName() != "headless")
                ok &= Check(DisplayServer.ClipboardGet().Contains("Device: "), "COPIAR puts it on the clipboard");
            return ok;
        }

        private ModelLoadStatus Status() =>
            Scene()?.FindChildren("*", "", true, false).OfType<ModelLoadStatus>().FirstOrDefault();

        private Node Scene() => GetTree().CurrentScene;

        private void CloseCards()
        {
            foreach (var card in Scene().FindChildren("*", "", true, false).OfType<G3MM4.Game.Cases.UI.CaseInterestInspectionUI>())
                card.Hide();
        }

        private async Task<bool> Enter(string path)
        {
            GetTree().ChangeSceneToFile(path);
            string name = Path.GetFileNameWithoutExtension(path);
            return await WaitUntil(() => Scene()?.Name == name, name);
        }

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            return condition;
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

        private async Task Seconds(double seconds) =>
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null || DisplayServer.GetName() == "headless") return;
            await Seconds(1.5);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }
    }
}
