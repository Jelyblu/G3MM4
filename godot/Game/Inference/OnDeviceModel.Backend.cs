using System;
using System.IO;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Which backend the model runs on, and how the game recovers when GPU misbehaves: the player's
    /// USAR CPU / PROBAR GPU (kept in user://llm/settings.cfg), a GPU that fails at load or at a
    /// reply (moves to CPU), a GPU load that hangs (CPU from the next launch, since the plugin's
    /// one worker is still inside it), and launches that die during the preload (markers read at
    /// start; two in a row and it waits for the player).
    /// </summary>
    public partial class OnDeviceModel
    {
        private const string PreloadMarker = "preload_running", GpuInitMarker = "gpu_init", GpuReplyMarker = "gpu_reply";

        private CallMarker _preloadMarker, _replyMarker;
        private bool _reloadWanted, _gpuHang, _movedToCpu;

        /// <summary>What this phone remembers (backend choice, GPU off, crashed launches).</summary>
        public OnDeviceSettings Settings { get; private set; }

        /// <summary>The previous launch died during the preload or inside a GPU call (the report adds its log).</summary>
        public bool PreviousRunDied { get; private set; }

        /// <summary>True when the next load would start on CPU (the card then offers PROBAR GPU).</summary>
        public bool PrefersCpu => Backend == AccelerationBackend.CPU || (Settings?.UsesCpuOnly ?? false);

        /// <summary>USAR CPU: remembered, and the model reloads on CPU now (or at the next launch if GPU hangs).</summary>
        public void UseCpu()
        {
            if (!IsActive) return;
            EnsureCore();
            Settings.UseCpu();
            SaveSettings();
            LlmLog.Info("the player chose CPU");
            _reloadWanted = true;
            ApplyPendingReload();
        }

        /// <summary>PROBAR GPU: forgets the choice and any GPU block, and reloads trying GPU first.</summary>
        public void TryGpu()
        {
            if (!IsActive) return;
            EnsureCore();
            Settings.TryGpu();
            SaveSettings();
            _movedToCpu = false;
            LlmLog.Info("the player asked to try GPU again");
            _reloadWanted = true;
            ApplyPendingReload();
        }

        private void Preload(bool byPlayer)
        {
            if (!IsActive) return;
            EnsureCore();
            if (!Loader.WouldStart) return;
            if (!byPlayer && Settings.HoldAutostart)
            {
                if (Loader.Failure != OnDeviceLoadFailure.Held)
                    Loader.Hold($"{Settings.CrashedPreloads} launches in a row closed while the model loaded");
                return;
            }
            var attempts = Settings.Attempts(Backend);
            if (attempts.Count == 1 && Backend != AccelerationBackend.CPU)
                LlmLog.Info(Settings.GpuBlockedReason != null ? $"GPU off on this phone ({Settings.GpuBlockedReason}): loading on CPU" : "loading on CPU (the player's choice)");
            Loader.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);
            if (Loader.Start(ModelFile, InferenceConfig.Default, attempts)) _preloadMarker.Arm("preload");
        }

        // Every frame: close the crash marker when the load ends, notice a GPU hang, and show why it runs where it runs.
        private void WatchLoad()
        {
            if (_preloadMarker.IsArmed && !Loader.IsBusy)
            {
                _preloadMarker.Disarm();
                if (Settings.CrashedPreloads != 0) { Settings.PreloadFinished(); SaveSettings(); }
            }
            bool hung = _gpuHang ? Loader.IsBusy && Loader.Backend == AccelerationBackend.GPU : Loader.GpuHung;
            if (hung && !_gpuHang)
            {
                // The plugin's one worker is inside the GPU call: a CPU load would queue behind it.
                Settings.GpuBlockedReason ??= "the GPU load hung";
                SaveSettings();
                LlmLog.Info("GPU load hung: the next launch starts on CPU (a CPU load now would wait behind it)");
            }
            _gpuHang = hung;
            ApplyPendingReload();
            Loader.Notice = Notice();
        }

        private string Notice()
        {
            if (Texts == null) return null;
            if (_gpuHang && Loader.Stage != OnDeviceLoadStage.Failed) return Texts.RestartForCpu;
            if (_reloadWanted && _gpuHang) return Texts.RestartForCpu;
            if (Loader.Backend != AccelerationBackend.CPU || Backend == AccelerationBackend.CPU) return null;
            if (_movedToCpu) return Texts.MovedToCpu;
            return Settings.GpuBlockedReason != null && Loader.FallbackReason == null ? Texts.GpuOff.Replace("{ERROR}", Settings.GpuBlockedReason) : null;
        }

        private void ApplyPendingReload()
        {
            if (!_reloadWanted || Loader.IsBusy) return;
            _reloadWanted = false;
            var wanted = Settings.Attempts(Backend)[0];
            if (Loader.Stage == OnDeviceLoadStage.Ready && Loader.Backend == wanted) return;
            LlmLog.Info($"reloading the model on {wanted}");
            Loader.Forget();
            Preload(byPlayer: true);
        }

        private void OnAttemptFailed(AccelerationBackend backend, string error)
        {
            if (backend != AccelerationBackend.GPU) return;
            if (Settings.BlockGpu($"GPU load failed: {error}")) SaveSettings();
        }

        // M1: a GPU that loads but cannot answer. The request that failed already reported its error.
        private void OnGpuReplyFailed(string reason)
        {
            if (!IsInstanceValid(this) || Loader == null) return;
            LlmLog.Info($"{reason}: moving to CPU");
            Settings.GpuBlockedReason = reason;
            SaveSettings();
            _movedToCpu = true;
            _reloadWanted = true;
            ApplyPendingReload();
        }

        private void ForgetRunState() => _reloadWanted = _gpuHang = _movedToCpu = false;

        private void ReadLaunchMarkers()
        {
            _preloadMarker = NewMarker(PreloadMarker);
            _replyMarker = NewMarker(GpuReplyMarker);
            Settings = OnDeviceSettingsStore.Load(MarkerPath("settings.cfg"));
            if (Settings.ForgetBuildProblemBlock()) LlmLog.Info("settings: GPU was off because of a broken build, not the phone: trying GPU again");
            bool preloadDied = TakeMarker(PreloadMarker) != null;
            string gpuInit = TakeMarker(GpuInitMarker), gpuReply = TakeMarker(GpuReplyMarker);
            string gpuDied = gpuInit != null ? "the app closed inside GPU init" : gpuReply != null ? "the app closed inside a GPU reply" : null;
            PreviousRunDied = preloadDied || gpuDied != null;
            string line = Settings.ApplyLaunchMarkers(preloadDied, gpuDied);
            if (line != null) LlmLog.Info(line);
            if (Settings.UsesCpuOnly) LlmLog.Info($"settings: CPU only ({Settings.GpuBlockedReason ?? "the player's choice"})");
            SaveSettings();
        }

        private void SuspendMarkers(bool suspend)
        {
            foreach (var marker in new[] { _preloadMarker, _replyMarker })
            {
                if (marker == null) continue;
                if (suspend) marker.Suspend();
                else marker.Resume();
            }
        }

        private CallMarker NewMarker(string name)
        {
            string path = MarkerPath(name);
            return new CallMarker(what => File.WriteAllText(path, what), () => File.Delete(path)) { OnError = LlmLog.Info };
        }

        private string TakeMarker(string name)
        {
            try
            {
                string path = MarkerPath(name);
                if (!File.Exists(path)) return null;
                string what = File.ReadAllText(path);
                File.Delete(path);
                return what;
            }
            catch (Exception ex)
            {
                LlmLog.Info($"marker {name}: {ex.Message}");
                return null;
            }
        }

        private void SaveSettings() => OnDeviceSettingsStore.Save(Settings, MarkerPath("settings.cfg"));

        private string MarkerPath(string name)
        {
            string dir = ProjectSettings.GlobalizePath(MarkerDir);
            try { Directory.CreateDirectory(dir); }
            catch (Exception ex) { LlmLog.Info($"marker dir {dir}: {ex.Message}"); }
            return Path.Combine(dir, name);
        }
    }
}
