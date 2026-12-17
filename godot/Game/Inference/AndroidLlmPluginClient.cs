using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// C# side of the G3MM4 Android LLM plugins (godot/android/plugins): the Godot port of
    /// Unity's <c>LiteRtLmClient</c> + <c>MediaPipeJni</c>. Both plugins share one protocol:
    /// <c>load</c> answers with the <c>load_finished</c> signal; <c>generate</c> answers with
    /// <c>generation_token</c>* then <c>generation_done</c> or <c>generation_failed</c>.
    ///
    /// The engine core calls this from worker threads, but Godot singletons are only called from
    /// the main thread: every plugin call is posted there and the worker waits, as Unity's worker
    /// waited on the JNI listener. The plugins emit their signals on Godot's main thread.
    ///
    /// Each plugin holds one native model, where Unity gave every engine its own bridge: only one
    /// client per plugin may have a model loaded at a time, and a second load fails until the first
    /// client is disposed. The game keeps one client for the whole run (<see cref="OnDeviceModel"/>).
    /// </summary>
    public sealed partial class AndroidLlmPluginClient : IOnDeviceLlm, IReportsLoadStage
    {
        private readonly string _singletonName;
        private readonly string _cacheDir;
        private readonly SynchronizationContext _main;
        private readonly ConcurrentDictionary<int, Request> _requests = new ConcurrentDictionary<int, Request>();
        private readonly ManualResetEventSlim _loaded = new ManualResetEventSlim(false);
        private readonly Callable _onLoadFinished;
        private readonly Callable _onToken;
        private readonly Callable _onDone;
        private readonly Callable _onFailed;
        private readonly Callable _onStage;
        private readonly Callable _onNativeLog;
        private GodotObject _plugin;

        // Every client hears every signal of the shared singleton, so request ids must be unique
        // across clients, and the plugin's one model belongs to one client (main thread only).
        private static int _nextRequestId;
        private static readonly Dictionary<string, AndroidLlmPluginClient> Owners = new Dictionary<string, AndroidLlmPluginClient>();

        /// <summary>LiteRtLmPlugin.kt returns this from protocolVersion(); bump both when a signature changes.</summary>
        public const int ProtocolVersion = 3;

        /// <summary>MediaPipePlugin.kt's protocol: version 1, without load_stage and native_log.</summary>
        public const int MediaPipeProtocolVersion = 1;

        /// <summary>
        /// What the status calls a timeout (<see cref="OnDeviceModelLoader.Timeout"/>). The worker
        /// waits longer (<see cref="LoadWaitLimit"/>), so a slow phone that answers late still loads.
        /// </summary>
        public static readonly TimeSpan LoadTimeout = TimeSpan.FromMinutes(5);

        /// <summary>A load that never answers (a plugin call Godot could not dispatch) frees its worker after this.</summary>
        public static readonly TimeSpan LoadWaitLimit = TimeSpan.FromMinutes(30);

        /// <summary>
        /// A reply that gives no end in this time is cancelled and fails, so a hung native call
        /// cannot hold the shared model (and every request after it) for the rest of the run.
        /// </summary>
        public static readonly TimeSpan GenerationTimeout = TimeSpan.FromMinutes(3);

        /// <summary>File the plugin keeps only while a GPU Engine.initialize() runs (empty = none).</summary>
        public string GpuMarkerPath { get; set; } = "";

        private static int _nextLoadId;
        private volatile int _loadId;

        /// <summary>The plugin's load stage ("engine", "model"), on the main thread.</summary>
        public Action<string> StageReported { get; set; }

        private int _replies;
        private bool _loadOk;
        private string _loadError;

        /// <summary>Must be constructed on the main thread (the engine node does it in _EnterTree).</summary>
        public AndroidLlmPluginClient(string singletonName, string cacheDir)
        {
            _singletonName = singletonName;
            _cacheDir = cacheDir ?? string.Empty;
            _main = SynchronizationContext.Current;
            // MediaPipe's load_finished has no load id: it answers for the current load.
            _onLoadFinished = singletonName == AndroidRuntime.LiteRtPluginSingleton
                ? Callable.From<int, bool, string>(OnLoadFinished)
                : Callable.From<bool, string>((ok, error) => OnLoadFinished(_loadId, ok, error));
            _onToken = Callable.From<int, string>(OnToken);
            _onDone = Callable.From<int>(OnDone);
            _onFailed = Callable.From<int, string>(OnFailed);
            _onStage = Callable.From<string>(stage => StageReported?.Invoke(stage));
            _onNativeLog = Callable.From<string>(line => LlmLog.Info("native: " + line));
        }

        private bool IsLiteRt => _singletonName == AndroidRuntime.LiteRtPluginSingleton;

        public void Load(string modelPath, InferenceConfig config)
        {
            _loaded.Reset();
            int loadId = _loadId = Interlocked.Increment(ref _nextLoadId);
            int maxTokens = IsLiteRt ? Math.Max(AndroidRuntime.LiteRtContextTokens, config.MaxTokens) : config.MaxTokens;
            OnMain(() =>
            {
                EnsurePlugin();
                if (Owners.TryGetValue(_singletonName, out var owner) && owner != this)
                    throw new InvalidOperationException(
                        $"{_singletonName} already has a model loaded by another engine; only one on-device engine can be loaded at a time.");
                Owners[_singletonName] = this;
                if (IsLiteRt)
                    _plugin.Call("load", loadId, modelPath, AndroidRuntime.BackendName(config.Backend), maxTokens,
                        config.TopK, (double)config.Temperature, config.RandomSeed, _cacheDir, GpuMarkerPath ?? "");
                else
                    _plugin.Call("load", modelPath, AndroidRuntime.BackendName(config.Backend), maxTokens,
                        config.TopK, (double)config.Temperature, config.RandomSeed, _cacheDir);
            });
            if (!_loaded.Wait(LoadWaitLimit))
                throw new TimeoutException(
                    $"{_singletonName}: the model load did not answer in {LoadWaitLimit.TotalMinutes:0} minutes.");
            if (!_loadOk) throw new InvalidOperationException(_loadError ?? $"{_singletonName}: load failed");
        }

        public string Generate(string prompt, InferenceConfig config) =>
            Run(prompt, config, null, CancellationToken.None, stream: false);

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct) =>
            Run(prompt, config, onToken, ct, stream: true);

        public void ResetSession() => OnMain(() => _plugin?.Call("resetSession"));

        public void Dispose() => OnMain(() =>
        {
            if (_plugin == null) return;
            if (Owners.TryGetValue(_singletonName, out var owner) && owner == this)
            {
                Owners.Remove(_singletonName);
                _plugin.Call("close");
            }
            _plugin.Disconnect("load_finished", _onLoadFinished);
            _plugin.Disconnect("generation_token", _onToken);
            _plugin.Disconnect("generation_done", _onDone);
            _plugin.Disconnect("generation_failed", _onFailed);
            if (IsLiteRt)
            {
                _plugin.Disconnect("load_stage", _onStage);
                _plugin.Disconnect("native_log", _onNativeLog);
            }
            _plugin = null;
            foreach (var pending in _requests.Values) Fail(pending, "The on-device model was unloaded.");
        });

        private string Run(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct, bool stream)
        {
            int id = Interlocked.Increment(ref _nextRequestId);
            var request = new Request(onToken, ct, new GenerationTimer(() => Clock.Elapsed));
            _requests[id] = request;
            try
            {
                OnMain(() => _plugin.Call("generate", id, prompt, config.TopK, AndroidRuntime.LiteRtTopP,
                    (double)config.Temperature, config.RandomSeed, stream));
                var waited = System.Diagnostics.Stopwatch.StartNew();
                while (!request.Done.Wait(50))
                {
                    if (waited.Elapsed > GenerationTimeout)
                    {
                        OnMain(() => _plugin?.Call("cancel"));
                        Fail(request, $"no answer in {GenerationTimeout.TotalMinutes:0} minutes (cancelled)");
                        break;
                    }
                    if (!ct.IsCancellationRequested) continue;
                    OnMain(() => _plugin?.Call("cancel"));
                    throw new OperationCanceledException(ct);
                }
            }
            finally
            {
                _requests.TryRemove(id, out _);
                OnMain(() => _plugin?.Call("release"));
            }

            request.Timer.Finish();
            int reply = Interlocked.Increment(ref _replies);
            string label = $"{(reply == 1 ? "first reply" : "reply " + reply)} ({(stream ? "streamed" : "whole")}, prompt {prompt.Length} chars{(ct.IsCancellationRequested ? ", cancelled" : "")})";
            LlmLog.Info(request.Timer.Summary(label) + (request.Error != null ? $", failed: {request.Error}" : ""));
            if (request.Error != null) throw new InvalidOperationException(request.Error);
            return request.Text.ToString();
        }
    }
}
