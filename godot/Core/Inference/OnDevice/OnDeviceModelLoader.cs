using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace G3MM4.Inference
{
    /// <summary>
    /// Drives the one shared on-device model through its load: the stages the status shows, the
    /// elapsed time, the timeout and the GPU → CPU fallback. It loads through an
    /// <see cref="InferenceEngineCore"/> that every engine node of every scene shares, so a model
    /// loaded at game start is Ready when a case asks for it. Main thread only: the load itself
    /// runs on the core's worker, and <see cref="Tick"/> picks up what it did.
    /// </summary>
    public sealed class OnDeviceModelLoader
    {
        private readonly InferenceEngineCore _core;
        private readonly Func<TimeSpan> _clock;
        private IReadOnlyList<AccelerationBackend> _attempts = Array.Empty<AccelerationBackend>();
        private int _index;
        private string _modelFile;
        private InferenceConfig _config;
        private Task _task;
        private TimeSpan _loadStarted, _attemptStarted, _frozenElapsed;
        private OnDeviceLoadStage _loadingStage;
        private volatile bool _pathResolved;
        private bool _timedOut;

        public OnDeviceModelLoader(InferenceEngineCore core, Func<TimeSpan> clock, TimeSpan timeout)
        {
            _core = core ?? throw new ArgumentNullException(nameof(core));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Timeout = timeout;
        }

        /// <summary>How long one backend may take before the status calls it failed.</summary>
        public TimeSpan Timeout { get; set; }

        /// <summary>Diagnostic lines (the game tags them [G3MM4 LLM]).</summary>
        public Action<string> Log { get; set; }

        /// <summary>Around each attempt, with its backend: the game keeps a GPU crash marker with these.</summary>
        public Action<AccelerationBackend> AttemptStarting { get; set; }
        public Action<AccelerationBackend> AttemptEnded { get; set; }

        public OnDeviceLoadStage Stage { get; private set; } = OnDeviceLoadStage.Idle;
        public OnDeviceLoadFailure Failure { get; private set; }
        /// <summary>The backend being tried, or the one that loaded.</summary>
        public AccelerationBackend Backend { get; private set; }
        public string Error { get; private set; }
        /// <summary>Why an earlier backend was dropped ("GPU: …"), or null.</summary>
        public string FallbackReason { get; private set; }
        public TimeSpan? LoadTime { get; private set; }
        /// <summary>A load is running on the worker (also after a timeout, which does not stop it).</summary>
        public bool IsBusy => _task != null;

        /// <summary>False while a load runs or the model is loaded: <see cref="Start"/> would do nothing.</summary>
        public bool WouldStart => !IsBusy && !(Stage == OnDeviceLoadStage.Ready && _core.State == ModelLoadState.Ready);

        public bool IsLoading => Stage is OnDeviceLoadStage.Searching or OnDeviceLoadStage.StartingEngine or OnDeviceLoadStage.LoadingModel;

        /// <summary>Since the load started; frozen once it is ready or failed.</summary>
        public TimeSpan Elapsed => IsLoading ? _clock() - _loadStarted : _frozenElapsed;

        /// <summary>
        /// Starts loading unless a load is running or the model is already loaded: scenes and the
        /// download can all ask, and only the first one loads.
        /// </summary>
        public bool Start(string modelFile, InferenceConfig config, IReadOnlyList<AccelerationBackend> attempts)
        {
            if (!WouldStart) return false;
            if (attempts == null || attempts.Count == 0) throw new ArgumentException("No backend to try.", nameof(attempts));
            _modelFile = modelFile;
            _config = config;
            _attempts = attempts;
            _index = 0;
            _loadStarted = _clock();
            FallbackReason = null;
            LoadTime = null;
            Log?.Invoke($"load requested: {modelFile}, backends {string.Join(" → ", attempts)}, timeout {Timeout.TotalSeconds:0} s");
            BeginAttempt();
            return true;
        }

        /// <summary>
        /// REINTENTAR after a timeout while the native load still runs: wait for it again with a
        /// fresh timeout rather than stacking a second load on the plugin's one worker.
        /// </summary>
        public bool Rearm()
        {
            if (!IsBusy || Stage != OnDeviceLoadStage.Failed) return false;
            _timedOut = false;
            _attemptStarted = _clock();
            Stage = _loadingStage;
            Failure = OnDeviceLoadFailure.None;
            Error = null;
            Log?.Invoke($"retry: still waiting for the {Backend} load already running");
            return true;
        }

        /// <summary>The plugin says which stage the native load reached (main thread).</summary>
        public void ReportNativeStage(OnDeviceLoadStage stage)
        {
            if (!IsBusy) return;
            _loadingStage = stage;
            if (IsLoading) Stage = stage;
        }

        /// <summary>Call every frame. True when something the status shows changed.</summary>
        public bool Tick()
        {
            if (_task == null) return false;
            bool changed = false;
            if (_pathResolved && _loadingStage == OnDeviceLoadStage.Searching)
            {
                _loadingStage = OnDeviceLoadStage.StartingEngine;
                if (IsLoading) Stage = _loadingStage;
                changed = true;
            }
            if (_task.IsCompleted)
            {
                Complete();
                return true;
            }
            if (!_timedOut && _clock() - _attemptStarted > Timeout)
            {
                _timedOut = true;
                Fail(OnDeviceLoadFailure.Timeout, $"no answer in {Timeout.TotalMinutes:0.#} min");
                Log?.Invoke($"timeout: the {Backend} load gave no answer in {Timeout.TotalSeconds:0} s (it keeps running; a late answer still counts)");
                changed = true;
            }
            return changed;
        }

        private void BeginAttempt()
        {
            Backend = _attempts[_index];
            _timedOut = false;
            _pathResolved = false;
            _attemptStarted = _clock();
            _loadingStage = OnDeviceLoadStage.Searching;
            Stage = OnDeviceLoadStage.Searching;
            Failure = OnDeviceLoadFailure.None;
            Error = null;
            var config = _config;
            config.Backend = Backend;
            Log?.Invoke($"attempt {_index + 1}/{_attempts.Count}: backend {Backend}");
            AttemptStarting?.Invoke(Backend);
            _task = _core.LoadModelAsync(_modelFile, config, new PathProgress(this), CancellationToken.None);
        }

        private void Complete()
        {
            Task finished = _task;
            _task = null;
            AttemptEnded?.Invoke(Backend);
            TimeSpan attempt = _clock() - _attemptStarted;
            if (finished.Status == TaskStatus.RanToCompletion)
            {
                Stage = OnDeviceLoadStage.Ready;
                Failure = OnDeviceLoadFailure.None;
                Error = null;
                LoadTime = _clock() - _loadStarted;
                _frozenElapsed = LoadTime.Value;
                Log?.Invoke($"ready on {Backend}: this backend took {attempt.TotalSeconds:0.0} s, the whole load {LoadTime.Value.TotalSeconds:0.0} s{(_timedOut ? " (after the timeout)" : "")}");
                return;
            }

            Exception error = finished.Exception?.GetBaseException();
            if (error is FileNotFoundException)
            {
                Stage = OnDeviceLoadStage.NotInstalled;
                _frozenElapsed = TimeSpan.Zero;
                Log?.Invoke($"model not on the device yet: {error.Message}");
                return;
            }

            string reason = error == null ? "cancelled" : $"{error.GetType().Name}: {error.Message}";
            Log?.Invoke($"{Backend} load failed after {attempt.TotalSeconds:0.0} s: {reason}");
            if (_index + 1 < _attempts.Count)
            {
                FallbackReason = $"{Backend}: {error?.Message ?? reason}";
                _index++;
                BeginAttempt();
                return;
            }
            Fail(OnDeviceLoadFailure.Error, error?.Message ?? reason);
        }

        private void Fail(OnDeviceLoadFailure failure, string error)
        {
            _frozenElapsed = _clock() - _loadStarted;
            Stage = OnDeviceLoadStage.Failed;
            Failure = failure;
            Error = error;
        }

        // The core reports 0.5 once the path is resolved, from whatever thread it is on.
        private sealed class PathProgress : IProgress<float>
        {
            private readonly OnDeviceModelLoader _owner;
            public PathProgress(OnDeviceModelLoader owner) => _owner = owner;
            public void Report(float value)
            {
                if (value >= 0.5f) _owner._pathResolved = true;
            }
        }
    }
}
