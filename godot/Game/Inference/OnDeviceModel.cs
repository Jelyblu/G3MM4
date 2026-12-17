using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference.Data;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Owner of the one on-device model for the whole run: the autoload
    /// res://Scenes/System/OnDeviceModel.tscn. On the phone it starts loading as soon as the game
    /// starts (or the download finishes) and keeps the model across scene changes; every
    /// <see cref="GemmaEngine"/> of every scene shares its engine core, so a case finds the model
    /// Ready and freeing a scene never unloads it. An autoload and not a static holder because the
    /// load needs a node: it ticks each frame (stages, timeout), and it is a data-only node, so the
    /// status UI stays in each scene (<see cref="UI.ModelLoadStatus"/>). Off the phone (Ollama) it
    /// does nothing. Reached only through <see cref="Resolve"/>.
    /// Not a [GlobalClass]: a global class may not share the autoload's name.
    /// </summary>
    public partial class OnDeviceModel : Node
    {
        private static OnDeviceModel s_active;
        private static IOnDeviceLlm s_simulated;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        /// <summary>Path under the app's files folder (the download puts it there; see model-download.md).</summary>
        [Export] public string ModelFile { get; set; } = GemmaEngine.DefaultAndroidModel;
        /// <summary>Auto and GPU try GPU then CPU; CPU only tries CPU.</summary>
        [Export] public AccelerationBackend Backend { get; set; } = AccelerationBackend.Auto;
        [Export] public double TimeoutSeconds { get; set; } = AndroidLlmPluginClient.LoadTimeout.TotalSeconds;
        [Export] public bool PreloadOnStart { get; set; } = true;
        /// <summary>The GPU crash marker lives here (user:// on the phone).</summary>
        [Export] public string MarkerDir { get; set; } = "user://llm";
        [Export] public ModelLoadTexts Texts { get; set; }

        private OnDeviceEngineCore _core;
        private AndroidLlmPluginClient _client;

        /// <summary>True on the phone, or in a diagnostics run that simulates it.</summary>
        public static bool RunsOnDevice => OS.HasFeature("android") || s_simulated != null;

        public bool IsActive => RunsOnDevice;
        public OnDeviceModelLoader Loader { get; private set; }

        /// <summary>The autoload, or null (a scene run without it).</summary>
        public static OnDeviceModel Resolve(Node from) =>
            s_active != null && IsInstanceValid(s_active) ? s_active : null;

        /// <summary>Diagnostics only: act as on the phone over a fake runtime. Call before the scenes that use it load.</summary>
        public static void SimulateForDiagnostics(IOnDeviceLlm fake) => s_simulated = fake;

        public override void _EnterTree()
        {
            if (Resolve(this) != null && s_active != this)
            {
                QueueFree();
                return;
            }
            s_active = this;
        }

        public override void _Ready()
        {
            if (IsActive && PreloadOnStart) Preload();
        }

        public override void _Notification(int what)
        {
            if (what != NotificationPredelete || s_active != this) return;
            s_active = null;
            _core?.Dispose();
        }

        public override void _Process(double delta)
        {
            Loader?.Tick();
        }

        /// <summary>The core every GemmaEngine shares on the phone. Created on first use.</summary>
        public InferenceEngineCore SharedCore()
        {
            EnsureCore();
            return _core;
        }

        /// <summary>Starts the load unless it is running or done. The download calls it when it finishes.</summary>
        public void Preload()
        {
            if (!IsActive) return;
            EnsureCore();
            if (!Loader.WouldStart) return;
            var attempts = OnDeviceBackendPolicy.Attempts(Backend, GpuBlocked());
            Loader.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);
            Loader.Start(ModelFile, InferenceConfig.Default, attempts);
        }

        /// <summary>REINTENTAR: wait again for a load still running, or start a new one.</summary>
        public void Retry()
        {
            if (Loader != null && Loader.Rearm()) return;
            Preload();
        }

        /// <summary>For a line that waits on the LLM: null when there is nothing to say (ready, or off the phone).</summary>
        public string WaitingCaption() =>
            IsActive && Loader != null && Texts != null ? ModelLoadStatusText.WaitingCaption(Texts, Loader) : null;

        /// <summary>True when <paramref name="engine"/> runs on this model.</summary>
        public bool Hosts(IInferenceEngine engine) =>
            _core != null && engine is GemmaEngine gemma && gemma.UsesCore(_core);

        private void EnsureCore()
        {
            if (_core != null) return;
            IOnDeviceLlm llm = s_simulated;
            if (llm == null)
            {
                _client = new AndroidLlmPluginClient(AndroidRuntime.LiteRtPluginSingleton, OS.GetCacheDir());
                llm = _client;
            }
            InferenceLog.Warning = GD.PushWarning;
            InferenceLog.Error = GD.PushError;
            _core = new OnDeviceEngineCore(llm)
            {
                Config = InferenceConfig.Default,
                MainThreadContext = SynchronizationContext.Current,
                ModelPathResolver = ResolveAndLog
            };
            Loader = new OnDeviceModelLoader(_core, () => Clock.Elapsed, TimeSpan.FromSeconds(TimeoutSeconds))
            {
                Log = LlmLog.Info,
                AttemptStarting = backend => SetGpuPending(backend == AccelerationBackend.GPU),
                AttemptEnded = _ => SetGpuPending(false)
            };
            if (llm is IReportsLoadStage staged) staged.StageReported = OnNativeStage;
            LlmLog.Info($"device {OS.GetModelName()}, {OS.GetName()} {OS.GetVersion()}, {OS.GetProcessorCount()} cores, app {ProjectSettings.GetSetting("application/config/version")}");
        }

        private void OnNativeStage(string stage)
        {
            if (stage == "model") Loader?.ReportNativeStage(OnDeviceLoadStage.LoadingModel);
            else if (stage == "engine") Loader?.ReportNativeStage(OnDeviceLoadStage.StartingEngine);
        }

        private async Task<string> ResolveAndLog(string file, IProgress<float> progress, CancellationToken ct)
        {
            string path = s_simulated != null ? ProjectSettings.GlobalizePath(MarkerDir.PathJoin(file)) : await ModelPathResolver.ResolveAsync(file, progress, ct);
            long size = File.Exists(path) ? new FileInfo(path).Length : -1;
            LlmLog.Info($"model path {path}, {(size < 0 ? "size unknown" : $"{size:N0} bytes ({size / 1048576.0:0} MB)")}");
            return path;
        }

        // A GPU load that never ended means the app died inside it (native crash or killed):
        // from then on this phone loads on CPU. Delete user://llm/gpu_blocked to try GPU again.
        private bool GpuBlocked()
        {
            string pending = Marker("gpu_pending"), blocked = Marker("gpu_blocked");
            if (File.Exists(pending))
            {
                File.Delete(pending);
                File.WriteAllText(blocked, DateTime.Now.ToString("O"));
                LlmLog.Info("the last GPU load never finished (the app closed or crashed in it): GPU is off on this phone from now on");
            }
            bool isBlocked = File.Exists(blocked);
            if (isBlocked && Backend != AccelerationBackend.CPU) LlmLog.Info($"GPU blocked by {blocked}: loading on CPU");
            return isBlocked;
        }

        private void SetGpuPending(bool pending)
        {
            string path = Marker("gpu_pending");
            if (pending) File.WriteAllText(path, DateTime.Now.ToString("O"));
            else if (File.Exists(path)) File.Delete(path);
        }

        private string Marker(string name)
        {
            string dir = ProjectSettings.GlobalizePath(MarkerDir);
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, name);
        }
    }
}
