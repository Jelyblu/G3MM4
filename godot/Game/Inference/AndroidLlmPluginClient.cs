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
    /// client is disposed.
    /// </summary>
    public sealed partial class AndroidLlmPluginClient : IOnDeviceLlm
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
        private GodotObject _plugin;

        // Every client hears every signal of the shared singleton, so request ids must be unique
        // across clients, and the plugin's one model belongs to one client (main thread only).
        private static int _nextRequestId;
        private static readonly Dictionary<string, AndroidLlmPluginClient> Owners = new Dictionary<string, AndroidLlmPluginClient>();

        /// <summary>The Kotlin plugins return this from protocolVersion(); bump both when a signature changes.</summary>
        public const int ProtocolVersion = 1;

        /// <summary>A load that never answers (a plugin call Godot could not dispatch) fails after this.</summary>
        public static readonly TimeSpan LoadTimeout = TimeSpan.FromMinutes(5);
        private bool _loadOk;
        private string _loadError;

        /// <summary>Must be constructed on the main thread (the engine node does it in _EnterTree).</summary>
        public AndroidLlmPluginClient(string singletonName, string cacheDir)
        {
            _singletonName = singletonName;
            _cacheDir = cacheDir ?? string.Empty;
            _main = SynchronizationContext.Current;
            _onLoadFinished = Callable.From<bool, string>(OnLoadFinished);
            _onToken = Callable.From<int, string>(OnToken);
            _onDone = Callable.From<int>(OnDone);
            _onFailed = Callable.From<int, string>(OnFailed);
        }

        private bool IsLiteRt => _singletonName == AndroidRuntime.LiteRtPluginSingleton;

        public void Load(string modelPath, InferenceConfig config)
        {
            _loaded.Reset();
            int maxTokens = IsLiteRt ? Math.Max(AndroidRuntime.LiteRtContextTokens, config.MaxTokens) : config.MaxTokens;
            OnMain(() =>
            {
                EnsurePlugin();
                if (Owners.TryGetValue(_singletonName, out var owner) && owner != this)
                    throw new InvalidOperationException(
                        $"{_singletonName} already has a model loaded by another engine; only one on-device engine can be loaded at a time.");
                Owners[_singletonName] = this;
                _plugin.Call("load", modelPath, AndroidRuntime.BackendName(config.Backend), maxTokens,
                    config.TopK, (double)config.Temperature, config.RandomSeed, _cacheDir);
            });
            if (!_loaded.Wait(LoadTimeout))
                throw new TimeoutException(
                    $"{_singletonName}: the model load did not answer in {LoadTimeout.TotalMinutes:0} minutes.");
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
            _plugin = null;
            foreach (var pending in _requests.Values) Fail(pending, "The on-device model was unloaded.");
        });

        private string Run(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct, bool stream)
        {
            int id = Interlocked.Increment(ref _nextRequestId);
            var request = new Request(onToken, ct);
            _requests[id] = request;
            try
            {
                OnMain(() => _plugin.Call("generate", id, prompt, config.TopK, AndroidRuntime.LiteRtTopP,
                    (double)config.Temperature, config.RandomSeed, stream));
                while (!request.Done.Wait(50))
                {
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

            if (request.Error != null) throw new InvalidOperationException(request.Error);
            return request.Text.ToString();
        }

        private void EnsurePlugin()
        {
            if (_plugin != null) return;
            if (!Engine.HasSingleton(_singletonName))
                throw new InvalidOperationException(
                    $"The {_singletonName} Android plugin is not in this build. Enable the G3MM4 Android LLM editor plugin and export with Gradle.");
            var plugin = Engine.GetSingleton(_singletonName);
            // Godot logs and returns nil when it cannot dispatch a plugin call, so a stale AAR
            // would otherwise leave the load waiting for a signal that never comes.
            int version = plugin.Call("protocolVersion").AsInt32();
            if (version != ProtocolVersion)
                throw new InvalidOperationException(
                    $"The {_singletonName} Android plugin speaks protocol {version}, this build expects {ProtocolVersion}. Rebuild the AARs (godot/android/plugins).");
            _plugin = plugin;
            _plugin.Connect("load_finished", _onLoadFinished);
            _plugin.Connect("generation_token", _onToken);
            _plugin.Connect("generation_done", _onDone);
            _plugin.Connect("generation_failed", _onFailed);
        }

        private void OnLoadFinished(bool ok, string error)
        {
            _loadOk = ok;
            _loadError = string.IsNullOrEmpty(error) ? null : error;
            _loaded.Set();
        }

        private void OnToken(int id, string token)
        {
            if (!_requests.TryGetValue(id, out var request)) return;
            if (request.Ct.IsCancellationRequested || string.IsNullOrEmpty(token)) return;
            request.Text.Append(token);
            request.OnToken?.Invoke(token);
        }

        private void OnDone(int id)
        {
            if (_requests.TryGetValue(id, out var request)) request.Done.Set();
        }

        private void OnFailed(int id, string message)
        {
            if (_requests.TryGetValue(id, out var request))
                Fail(request, string.IsNullOrEmpty(message) ? "On-device LLM error" : message);
        }

        private static void Fail(Request request, string message)
        {
            request.Error = message;
            request.Done.Set();
        }
    }
}
