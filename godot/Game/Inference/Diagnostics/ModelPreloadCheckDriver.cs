using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Inference.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Drives Scenes/Test/ModelPreloadCheck.tscn: the shared on-device model over a fake runtime
    /// (<see cref="ScriptedDeviceLlm"/>), on the desktop. Checks that the model loads once from game
    /// start, that the Lobby and a case show its stages and elapsed time, that a case waiting on
    /// Marius says the link is still loading and then gets the reply, that GPU falls back to CPU,
    /// that Lobby → case → Room 404 → Lobby keeps it loaded, that a failure and a timeout show
    /// their reason with a working REINTENTAR, the USAR CPU / PROBAR GPU switch, a GPU that cannot
    /// answer (moves to CPU), a GPU load that hangs, and the launch markers (GPU crash, crash loop).
    /// Uses save slot 94 and user://llm_check. Args: --quit-when-done, --shots-dir=/abs (windowed only).
    /// </summary>
    public partial class ModelPreloadCheckDriver : Node
    {
        private const string Tag = "[ModelPreloadCheck]";
        private const string LobbyPath = "res://Scenes/Lobby.tscn";
        private const string CasePath = "res://Scenes/Cases/Case01Test.tscn";
        private const string RoomPath = "res://Scenes/Cases/Case01Room404.tscn";

        [Export] public float StepTimeoutSeconds { get; set; } = 20f;
        [Export] public string MarkerDir { get; set; } = "user://llm_check";
        [Export] public int TestSaveSlot { get; set; } = 94;

        private readonly ScriptedDeviceLlm _llm = new ScriptedDeviceLlm();
        private OnDeviceModel _host;

        public override async void _Ready()
        {
            CallDeferred(Node.MethodName.Reparent, GetTree().Root);
            bool ok = false;
            var lobby = G3MM4.Game.Lobby.LobbyController.Resolve(this);
            int previousSlot = lobby?.SaveSlot ?? 0;
            string clipboard = DisplayServer.GetName() != "headless" ? DisplayServer.ClipboardGet() : null;
            lobby?.UseSaveSlot(TestSaveSlot);
            try { ok = await Run(); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            finally
            {
                if (_host != null && Directory.Exists(ProjectSettings.GlobalizePath(MarkerDir)))
                    Directory.Delete(ProjectSettings.GlobalizePath(MarkerDir), true);
                if (clipboard != null) DisplayServer.ClipboardSet(clipboard);
                if (lobby != null && IsInstanceValid(lobby))
                {
                    G3MM4.Game.Lobby.LobbySaveService.Clear(TestSaveSlot);
                    foreach (var f in new[] { "", ".bak", ".tmp", ".corrupted" })
                        File.Delete(G3MM4.Game.Lobby.LobbySaveService.PathForSlot(TestSaveSlot) + f);
                    lobby.UseSaveSlot(previousSlot);
                }
            }
            GD.Print(ok ? $"{Tag} OK" : $"{Tag} FAILED");
            // Let the last button click sound end: a playback alive at exit shows as a leak.
            await Seconds(1.0);
            if (OS.GetCmdlineUserArgs().Contains("--quit-when-done") && IsInstanceValid(this)) GetTree().Quit(ok ? 0 : 1);
        }

        private async Task<bool> Run()
        {
            await Frames(2);
            _host = OnDeviceModel.Resolve(this);
            if (!Check(_host != null && !_host.IsActive && _host.Loader == null, "the autoload exists and does nothing on the desktop")) return false;
            if (!await Enter(LobbyPath)) return false;
            await Frames(20);
            if (!Check(!Status().Visible, "desktop Lobby: no load status")) return false;

            _host.MarkerDir = MarkerDir;
            string dir = ProjectSettings.GlobalizePath(MarkerDir);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            OnDeviceModel.SimulateForDiagnostics(_llm);
            _host.Preload();
            return await SlowLoadInLobby()
                && await CaseWaitsForTheModel()
                && await SceneChangesKeepItLoaded()
                && await FailureAndRetry()
                && await TimeoutAndRetry()
                && await SwitchBackends()
                && await GpuReplyFails()
                && await GpuLoadHangs()
                && await GpuInitCrash()
                && await CrashLoopHolds()
                && await BackgroundIsNotACrash()
                && ReportAndCopy();
        }

        private async Task<bool> SlowLoadInLobby()
        {
            var loader = _host.Loader;
            bool ok = Check(_host.IsActive && loader != null && loader.IsLoading, "Preload starts a load");
            ok &= await WaitUntil(() => loader.Stage == OnDeviceLoadStage.LoadingModel, "the plugin's 'model' stage");
            await Seconds(1.3);
            var status = Status();
            status.Refresh();
            ok &= Check(status.Visible, "Lobby shows the load status");
            ok &= Check(status.StageLabel.Text.Contains("sintoniza") && status.StageLabel.Text.Contains("GPU"), $"stage line names the stage and GPU ('{status.StageLabel.Text}')");
            ok &= Check(status.ElapsedLabel.Text != "0:00", $"elapsed time counts ('{status.ElapsedLabel.Text}')");
            ok &= Check(!status.RetryButton.Visible && status.CopyButton.Visible, "no REINTENTAR while loading; COPIAR is there");
            await Shot("lobby_loading.png");
            return ok && Check(_llm.Loads == 1, "one load so far");
        }

        private async Task<bool> CaseWaitsForTheModel()
        {
            if (!await Enter(CasePath)) return false;
            await Frames(5);
            var engine = Scene().FindChildren("*", "", true, false).OfType<GemmaEngine>().FirstOrDefault();
            bool ok = Check(engine != null && engine.UsesCore(_host.SharedCore()), "the case's GemmaEngine shares the model");
            ok &= Check(engine?.State == ModelLoadState.Loading, $"the case finds it still loading ({engine?.State})");
            ok &= Check(_llm.Loads == 1, "entering the case did not start a second load");
            Status().Refresh();
            ok &= Check(Status().Visible, "the case shows the load status");

            var card = Scene().FindChildren("*", "", true, false).OfType<G3MM4.Game.Cases.UI.CaseInterestInspectionUI>().First();
            var item = Scene().FindChildren("*", "", true, false).OfType<G3MM4.Game.Cases.CaseInterestObject2D>().First();
            card.Show(item, true);
            await Seconds(0.6);
            // The caption carries the elapsed time, so compare the text before it.
            string caption = card.MariusWaiting.ShownCaption ?? "";
            ok &= Check(card.MariusWaiting.Visible && caption.Contains("aún se está estableciendo")
                        && _host.WaitingCaption().StartsWith(caption.Split('·')[0]),
                $"Marius's line says the link is still loading ('{card.MariusWaiting.ShownCaption}')");
            await Shot("case_loading.png");

            _llm.Finish("OpenCL library not found");
            ok &= await WaitUntil(() => _llm.Loads == 2, "the CPU attempt");
            ok &= Check(_host.Loader.Backend == AccelerationBackend.CPU && _host.Loader.FallbackReason.Contains("OpenCL"), "GPU failure falls back to CPU, with the reason kept");
            ok &= Check(_host.Settings.GpuBlockedReason?.Contains("OpenCL") == true && SettingsFile().Contains("OpenCL"), "and the phone remembers GPU is off");
            _llm.Finish();
            ok &= await WaitUntil(() => _host.Loader.Stage == OnDeviceLoadStage.Ready, "Ready on CPU");
            ok &= await WaitUntil(() => card.DetectiveLabel.Text.Contains("Marius responde"), "Marius's reply after the load");
            ok &= Check(!card.MariusWaiting.Visible, "the waiting line is gone");
            return ok && Check(engine.State == ModelLoadState.Ready, "the case's engine is Ready");
        }

        private async Task<bool> SceneChangesKeepItLoaded()
        {
            CloseCards();
            int unloads = _llm.Disposals;
            if (!await Enter(RoomPath)) return false;
            var engines = Scene().FindChildren("*", "", true, false).OfType<GemmaEngine>().ToArray();
            bool ok = Check(engines.Length > 0 && engines.All(e => e.State == ModelLoadState.Ready && e.UsesCore(_host.SharedCore())),
                $"Room 404's {engines.Length} engine(s) are Ready on arrival");
            if (!await Enter(LobbyPath)) return false;
            await Frames(10);
            Status().Refresh();
            ok &= Check(Status().Visible && Status().StageLabel.Text.StartsWith("Enlace listo"), $"Lobby keeps the ready card ('{Status().StageLabel.Text}')");
            await Shot("lobby_ready.png");
            // Entered without the case's return bridge: free the case's persisted controller as it would.
            var controller = G3MM4.Game.Cases.CaseController.RunningForDiagnostics;
            if (controller != null && controller.GetParent() == GetTree().Root) controller.QueueFree();
            return ok & Check(_llm.Loads == 2 && _llm.Disposals == unloads && _host.SharedCore().State == ModelLoadState.Ready,
                $"still loaded after Lobby → case → Room 404 → Lobby (loads {_llm.Loads}, unloads {_llm.Disposals})");
        }
    }
}
