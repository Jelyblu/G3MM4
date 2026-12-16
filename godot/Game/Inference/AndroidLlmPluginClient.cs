using System;
using System.Collections.Concurrent;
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
    /// </summary>
    public sealed class AndroidLlmPluginClient : IOnDeviceLlm
    {
        private readonly string _singletonName;
        private readonly string _cacheDir;
        private readonly SynchronizationContext _main;
        private readonly ConcurrentDictionary<int, Request> _requests = new ConcurrentDictionary<int, Request>();
        private readonly ManualResetEventSlim _loaded = new ManualResetEventSlim(false);
        private GodotObject _plugin;
        private int _nextRequestId;
        private bool _loadOk;
        private string _loadError;

        /// <summary>Must be constructed on the main thread (the engine node does it in _EnterTree).</summary>
        public AndroidLlmPluginClient(string singletonName, string cacheDir)
        {
            _singletonName = singletonName;
            _cacheDir = cacheDir ?? string.Empty;
            _main = SynchronizationContext.Current;
        }

        private bool IsLiteRt => _singletonName == AndroidRuntime.LiteRtPluginSingleton;

        public void Load(string modelPath, InferenceConfig config)
        {
            _loaded.Reset();
            int maxTokens = IsLiteRt ? Math.Max(AndroidRuntime.LiteRtContextTokens, config.MaxTokens) : config.MaxTokens;
            OnMain(() =>
            {
                EnsurePlugin();
                _plugin.Call("load", modelPath, AndroidRuntime.BackendName(config.Backend), maxTokens,
                    config.TopK, (double)config.Temperature, config.RandomSeed, _cacheDir);
            });
            _loaded.Wait();
            if (!_loadOk) throw new InvalidOperationException(_loadError ?? $"{_singletonName}: load failed");
        }

        public string Generate(string prompt, InferenceConfig config) =>
            Run(prompt, config, null, CancellationToken.None, stream: false);

        public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct) =>
            Run(prompt, config, onToken, ct, stream: true);

        public void ResetSession() => OnMain(() => _plugin?.Call("resetSession"));

        public void Dispose() => OnMain(() => _plugin?.Call("close"));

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
                    OnMain(() => _plugin.Call("cancel"));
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
            _plugin = Engine.GetSingleton(_singletonName);
            _plugin.Connect("load_finished", Callable.From<bool, string>(OnLoadFinished));
            _plugin.Connect("generation_token", Callable.From<int, string>(OnToken));
            _plugin.Connect("generation_done", Callable.From<int>(OnDone));
            _plugin.Connect("generation_failed", Callable.From<int, string>(OnFailed));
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
            if (!_requests.TryGetValue(id, out var request)) return;
            request.Error = string.IsNullOrEmpty(message) ? "On-device LLM error" : message;
            request.Done.Set();
        }

        /// <summary>Runs inline on the main thread, or posts there and blocks the calling worker until done.</summary>
        private void OnMain(Action action)
        {
            if (_main == null || SynchronizationContext.Current == _main)
            {
                action();
                return;
            }

            using var finished = new ManualResetEventSlim(false);
            Exception failure = null;
            _main.Post(_ =>
            {
                try { action(); }
                catch (Exception ex) { failure = ex; }
                finally { finished.Set(); }
            }, null);
            finished.Wait();
            if (failure != null) throw failure;
        }

        private sealed class Request
        {
            public Request(Action<string> onToken, CancellationToken ct)
            {
                OnToken = onToken;
                Ct = ct;
            }

            public readonly StringBuilder Text = new StringBuilder();
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public readonly Action<string> OnToken;
            public readonly CancellationToken Ct;
            public string Error;
        }
    }
}
