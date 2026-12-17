using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Inference.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>Failure, timeout and backend steps of the preload check, plus helpers.</summary>
    public partial class ModelPreloadCheckDriver
    {
        private async Task<bool> FailureAndRetry()
        {
            _host.SharedCore().UnloadModel();
            int loads = _llm.Loads;
            _host.Preload();
            bool ok = await WaitUntil(() => _llm.Loads == loads + 1, "a load");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.CPU, "with GPU off it goes straight to CPU");
            _llm.Finish("model file is corrupt");
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Failed, "the failure");
            var status = Status();
            status.Refresh();
            ok &= Check(status.Visible && status.RetryButton.Visible && status.BackendButton.Visible && status.CopyButton.Visible, "the failure shows REINTENTAR, the backend switch and COPIAR");
            ok &= Check(status.StageLabel.Text.Contains("no se pudo") && status.DetailLabel.Text.Contains("model file is corrupt"),
                $"and the reason ('{status.StageLabel.Text}' / '{Flat(status.DetailLabel.Text)}')");
            ok &= Check(status.DetailLabel.Text.Contains("La GPU está apagada") && status.BackendLabel.Text == "PROBAR GPU",
                $"GPU off is on the card, with PROBAR GPU ('{status.BackendLabel.Text}')");
            await Shot("lobby_failed.png");
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= await WaitUntil(() => _llm.Loads == loads + 2, "REINTENTAR starts a new load");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready after REINTENTAR");
        }

        private async Task<bool> TimeoutAndRetry()
        {
            _host.SharedCore().UnloadModel();
            int loads = _llm.Loads;
            _host.TimeoutSeconds = 1.0;
            _host.Preload();
            bool ok = await WaitUntil(() => _host.Loader.Failure == OnDeviceLoadFailure.Timeout, "the timeout");
            var status = Status();
            status.Refresh();
            ok &= Check(status.RetryButton.Visible && status.StageLabel.Text.Contains("no respondió"), $"the timeout is on screen ('{status.StageLabel.Text}')");
            await Shot("lobby_timeout.png");
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= Check(_host.Loader.IsLoading && _llm.Loads == loads + 1, "REINTENTAR waits for the running load instead of starting another");
            RestoreTimeout();
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready && _llm.Loads == loads + 1, "the late answer loads it");
        }

        private async Task<bool> SwitchBackends()
        {
            var status = Status();
            int loads = _llm.Loads;
            status.BackendButton.EmitSignal(BaseButton.SignalName.Pressed);
            bool ok = await WaitUntil(() => _llm.Loads == loads + 1, "PROBAR GPU reloads");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.GPU && _host.Settings.GpuBlockedReason == null && !SettingsFile().Contains("OpenCL"),
                "PROBAR GPU forgets the block, on disk too, and loads on GPU");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on GPU");
            status.Refresh();
            ok &= Check(status.BackendLabel.Text == "USAR CPU", $"on GPU the card offers USAR CPU ('{status.BackendLabel.Text}')");
            status.BackendButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= await WaitUntil(() => _llm.Loads == loads + 2, "USAR CPU reloads");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.CPU && SettingsFile().Contains("\"cpu\""), "USAR CPU loads on CPU and is saved");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on CPU");
            status.BackendButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= await WaitUntil(() => _llm.Loads == loads + 3, "back to GPU");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready && _host.Loader.Backend == AccelerationBackend.GPU, "Ready on GPU again");
        }

        private async Task<bool> GpuReplyFails()
        {
            int loads = _llm.Loads;
            _llm.EmptyGpuReplies = true;
            string reply = await _host.SharedCore().GenerateResponseAsync("ping");
            bool ok = Check(string.IsNullOrEmpty(reply), "the GPU reply comes back empty");
            ok &= await WaitUntil(() => _llm.Loads == loads + 1, "the reload after the empty reply");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.CPU && _host.Settings.GpuBlockedReason?.Contains("empty") == true,
                "an empty GPU reply moves the model to CPU and turns GPU off");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on CPU");
            var status = Status();
            status.Refresh();
            ok &= Check(status.DetailLabel.Text.Contains("La GPU falló al responder"), $"the card says why ('{Flat(status.DetailLabel.Text)}')");
            await Shot("lobby_moved_to_cpu.png");
            reply = await _host.SharedCore().GenerateResponseAsync("ping");
            _llm.EmptyGpuReplies = false;
            return ok & Check(reply == ScriptedDeviceLlm.Reply && !File.Exists(MarkerFile("gpu_reply")), "CPU answers, and no GPU reply marker is left");
        }

        private async Task<bool> GpuLoadHangs()
        {
            int loads = _llm.Loads;
            var status = Status();
            status.BackendButton.EmitSignal(BaseButton.SignalName.Pressed);
            bool ok = await WaitUntil(() => _llm.Loads == loads + 1, "PROBAR GPU");
            _host.TimeoutSeconds = 1.0;
            _host.Loader.Timeout = TimeSpan.FromSeconds(1);
            ok &= await WaitUntil(() => _host.Loader.GpuHung, "the GPU load to hang");
            await Frames(2);
            status.Refresh();
            ok &= Check(status.StageLabel.Text.Contains("Reinicia el juego") && _host.Settings.GpuBlockedReason?.Contains("hung") == true,
                $"a hung GPU load says to restart, and the next launch uses CPU ('{status.StageLabel.Text}')");
            status.BackendButton.EmitSignal(BaseButton.SignalName.Pressed);
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            status.Refresh();
            ok &= Check(_llm.Loads == loads + 1 && status.DetailLabel.Text.Contains("Reinicia el juego para probar con CPU"),
                $"USAR CPU and REINTENTAR do not queue a CPU load behind it ('{Flat(status.DetailLabel.Text)}')");
            await Shot("lobby_gpu_hung.png");
            RestoreTimeout();
            _llm.Finish("the GPU gave up");
            ok &= await WaitUntil(() => _llm.Loads == loads + 2, "the CPU attempt once the GPU call returns");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready && _host.Loader.Backend == AccelerationBackend.CPU, "Ready on CPU");
        }

        private void RestoreTimeout()
        {
            _host.TimeoutSeconds = 300;
            _host.Loader.Timeout = TimeSpan.FromMinutes(5);
        }

        private static string Flat(string text) => text.Replace('\n', ' ');

        private string MarkerFile(string name) => Path.Combine(ProjectSettings.GlobalizePath(MarkerDir), name);

        private string SettingsFile() => File.Exists(MarkerFile("settings.cfg")) ? File.ReadAllText(MarkerFile("settings.cfg")) : "";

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
