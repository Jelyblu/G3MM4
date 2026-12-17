using System;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>Connecting to the plugin singleton and handling its signals (main thread).</summary>
    public sealed partial class AndroidLlmPluginClient
    {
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
            int expected = IsLiteRt ? ProtocolVersion : MediaPipeProtocolVersion;
            if (version != expected)
                throw new InvalidOperationException(
                    $"The {_singletonName} Android plugin speaks protocol {version}, this build expects {expected}. Rebuild the AARs (godot/android/plugins).");
            _plugin = plugin;
            _plugin.Connect("load_finished", _onLoadFinished);
            _plugin.Connect("generation_token", _onToken);
            _plugin.Connect("generation_done", _onDone);
            _plugin.Connect("generation_failed", _onFailed);
            if (!IsLiteRt) return;
            _plugin.Connect("load_stage", _onStage);
            _plugin.Connect("native_log", _onNativeLog);
        }

        // An answer to an older load (a GPU load that hung and finished late) is not this load's answer.
        private void OnLoadFinished(int loadId, bool ok, string error)
        {
            if (loadId != _loadId)
            {
                LlmLog.Info($"ignored a late answer to load {loadId} (ok={ok}); waiting for load {_loadId}");
                return;
            }
            _loadOk = ok;
            _loadError = string.IsNullOrEmpty(error) ? null : error;
            _loaded.Set();
        }

        private void OnToken(int id, string token)
        {
            if (!_requests.TryGetValue(id, out var request)) return;
            if (request.Ct.IsCancellationRequested || string.IsNullOrEmpty(token)) return;
            request.Timer.Chunk(token);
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
