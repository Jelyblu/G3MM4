using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Launch steps of the preload check: the markers a crash would leave are written by hand and
    /// the autoload reads them again as a new launch would (<see cref="OnDeviceModel.RelaunchForDiagnostics"/>).
    /// </summary>
    public partial class ModelPreloadCheckDriver
    {
        private async Task<bool> GpuInitCrash()
        {
            WriteSettings(crashedPreloads: 0);
            File.WriteAllText(MarkerFile("gpu_init"), "GPU init");
            int loads = _llm.Loads;
            _host.RelaunchForDiagnostics();
            bool ok = await WaitUntil(() => _llm.Loads == loads + 1, "the load of the new launch");
            ok &= Check(_llm.Backends.Last() == AccelerationBackend.CPU && _host.PreviousRunDied && !File.Exists(MarkerFile("gpu_init"))
                        && _host.Settings.GpuBlockedReason?.Contains("GPU init") == true,
                "a launch after dying inside GPU init goes straight to CPU");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on CPU");
            if (!await Enter(LobbyPath)) return false;
            await Frames(5);
            Status().Refresh();
            return ok & Check(Status().DetailLabel.Text.Contains("La GPU está apagada") && Status().BackendLabel.Text == "PROBAR GPU",
                $"the card says GPU is off and offers PROBAR GPU ('{Flat(Status().DetailLabel.Text)}')");
        }

        private async Task<bool> CrashLoopHolds()
        {
            WriteSettings(crashedPreloads: 1);
            File.WriteAllText(MarkerFile("preload_running"), "preload");
            int loads = _llm.Loads;
            _host.RelaunchForDiagnostics();
            if (!await Enter(LobbyPath)) return false;
            await Frames(10);
            var status = Status();
            status.Refresh();
            bool ok = Check(_llm.Loads == loads && _host.Loader.Failure == OnDeviceLoadFailure.Held && _host.Settings.CrashedPreloads == 2,
                $"two launches in a row that died while loading: no autostart (loads {_llm.Loads - loads})");
            ok &= Check(status.Visible && status.StageLabel.Text.Contains("se cerró de golpe") && status.RetryButton.Visible
                        && status.BackendButton.Visible && status.CopyButton.Visible,
                $"the card says why, with REINTENTAR, the backend switch and COPIAR ('{status.StageLabel.Text}')");
            await Shot("lobby_held.png");
            status.RetryButton.EmitSignal(BaseButton.SignalName.Pressed);
            ok &= await WaitUntil(() => _llm.Loads == loads + 1, "REINTENTAR loads anyway");
            ok &= Check(File.Exists(MarkerFile("preload_running")), "the preload marker is set while it loads");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready");
            await Frames(2);
            return ok & Check(!File.Exists(MarkerFile("preload_running")) && _host.Settings.CrashedPreloads == 0 && SettingsFile().Contains("crashed_preloads=0"),
                "a finished preload clears the marker and the crash count");
        }

        private async Task<bool> BackgroundIsNotACrash()
        {
            _host.SharedCore().UnloadModel();
            _host.Loader.Forget();
            int loads = _llm.Loads;
            _host.Preload();
            bool ok = await WaitUntil(() => _llm.Loads == loads + 1, "a load");
            ok &= Check(File.Exists(MarkerFile("preload_running")), "the marker is set");
            _host.Notification((int)Node.NotificationApplicationPaused);
            ok &= Check(!File.Exists(MarkerFile("preload_running")), "going to the background takes it away (Android may kill a paused app)");
            _host.Notification((int)Node.NotificationApplicationResumed);
            ok &= Check(File.Exists(MarkerFile("preload_running")), "and coming back puts it back");
            _llm.Finish();
            return ok & await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready && !File.Exists(MarkerFile("preload_running")), "Ready, marker gone");
        }

        private bool ReportAndCopy()
        {
            string report = LlmReport.Build(_host);
            bool ok = Check(report.StartsWith("G3MM4 ") && report.Contains("Device: ") && report.Contains("backend CPU") && report.Contains("Settings: backend"), "the report has its header");
            ok &= Check(report.Contains("-- [G3MM4 LLM] --") && report.Contains("ready on CPU") && report.Contains("GPU init"), "and the LLM lines");
            int inBook = report.Split("-- godot.log (tail) --")[0].Split("[G3MM4 LLM]").Length;
            string tail = report.Contains("-- godot.log (tail) --") ? report.Split("-- godot.log (tail) --")[1] : "";
            string thisRun = tail.Contains("== this run ==") ? tail.Split("== this run ==")[1] : tail;
            ok &= Check(!thisRun.Contains("[G3MM4 LLM]"), "this run's LLM lines are not repeated in the log tail");
            ok &= Check(report.Length <= LlmReport.MaxChars, $"and fits a message ({report.Length} chars)");
            string small = LlmLogBook.BuildReport(new[] { "HEADER" }, Enumerable.Repeat(new string('x', 100), 50), "tail", 600);
            ok &= Check(small.StartsWith("HEADER") && small.Length <= 600, "a long LLM log loses its oldest lines, never the header");
            Status().CopyButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (DisplayServer.GetName() != "headless")
                ok &= Check(DisplayServer.ClipboardGet().Contains("Device: "), "COPIAR puts it on the clipboard");
            return ok && inBook > 1;
        }

        private void WriteSettings(int crashedPreloads) =>
            File.WriteAllText(MarkerFile("settings.cfg"), $"[llm]\n\nbackend=\"auto\"\ngpu_blocked=\"\"\ncrashed_preloads={crashedPreloads}\n");
    }
}
