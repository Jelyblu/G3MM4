using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// The diagnostic report the player sends us from a phone with no cable: a short header
    /// (version, device, Android, backend, model), the [G3MM4 LLM] lines and the tail of Godot's
    /// log file. Shared through Android's share sheet (the LiteRT-LM plugin's shareText) or copied
    /// to the clipboard, which also works on desktop.
    /// </summary>
    public static class LlmReport
    {
        /// <summary>Under WhatsApp's 65 536-character message limit, with room to spare.</summary>
        public const int MaxChars = 48_000;
        private const int TailBytes = 96 * 1024;
        private const int PreviousTailBytes = 24 * 1024;

        public static string Build(OnDeviceModel host)
        {
            var header = new List<string>
            {
                $"G3MM4 {ProjectSettings.GetSetting("application/config/version")} · {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"Device: {OS.GetModelName()} · {OS.GetName()} {OS.GetVersion()} · {OS.GetProcessorName()} ×{OS.GetProcessorCount()}",
            };
            var loader = host?.Loader;
            if (loader != null)
            {
                string load = loader.LoadTime is TimeSpan t ? $"loaded in {t.TotalSeconds:0.0} s" : $"elapsed {ModelLoadStatusText.Elapsed(loader.Elapsed)}";
                header.Add($"Model: {host.ModelFile} ({ModelSize(host)}) · backend {loader.Backend} · {loader.Stage}{(loader.Failure != OnDeviceLoadFailure.None ? " " + loader.Failure : "")} · {load}");
                if (!string.IsNullOrEmpty(loader.Error)) header.Add($"Error: {loader.Error}");
                if (!string.IsNullOrEmpty(loader.FallbackReason)) header.Add($"Fallback: {loader.FallbackReason}");
            }
            else header.Add("Model: not on-device (Ollama)");
            if (host?.Settings is OnDeviceSettings settings)
                header.Add($"Settings: backend {settings.PlayerBackend}{(settings.GpuBlockedReason != null ? $" · GPU off ({settings.GpuBlockedReason})" : "")} · crashed preloads {settings.CrashedPreloads}");
            // The previous run's log only when it died: that is where its crash is.
            string tail = WithoutLlmLines(LogTail(CurrentLogPath(), TailBytes));
            if (host?.PreviousRunDied == true && PreviousLogPath() is string previous)
                tail = $"== previous run ({Path.GetFileName(previous)}), which closed while loading ==\n{LogTail(previous, PreviousTailBytes)}\n== this run ==\n{tail}";
            return LlmLogBook.BuildReport(header, LlmLog.Book.Lines(), tail, MaxChars);
        }

        /// <summary>Opens Android's share sheet with the text. False when the plugin is missing (desktop, old APK).</summary>
        public static bool Share(string title, string text)
        {
            if (!Engine.HasSingleton(AndroidRuntime.LiteRtPluginSingleton)) return false;
            var plugin = Engine.GetSingleton(AndroidRuntime.LiteRtPluginSingleton);
            if (plugin.Call("protocolVersion").AsInt32() < AndroidLlmPluginClient.ProtocolVersion) return false;
            return plugin.Call("shareText", title ?? "", text ?? "").AsBool();
        }

        public static void Copy(string text) => DisplayServer.ClipboardSet(text ?? "");

        private static string ModelSize(OnDeviceModel host)
        {
            string dir = ModelPathResolver.AndroidFilesDir();
            string path = dir != null ? Path.Combine(dir, host.ModelFile) : null;
            return path != null && File.Exists(path) ? $"{new FileInfo(path).Length / 1048576.0:0} MB" : "size unknown";
        }

        private static string CurrentLogPath() =>
            ProjectSettings.GlobalizePath(ProjectSettings.GetSetting("debug/file_logging/log_path").AsString());

        // Godot renames the last run's log with a timestamp when it starts: the newest of those.
        private static string PreviousLogPath()
        {
            try
            {
                string current = CurrentLogPath();
                string dir = Path.GetDirectoryName(current);
                if (dir == null || !Directory.Exists(dir)) return null;
                string newest = null;
                DateTime newestTime = DateTime.MinValue;
                foreach (string file in Directory.GetFiles(dir, "*.log"))
                {
                    if (file == current) continue;
                    DateTime written = File.GetLastWriteTimeUtc(file);
                    if (written > newestTime) { newest = file; newestTime = written; }
                }
                return newest;
            }
            catch (Exception) { return null; }
        }

        // The [G3MM4 LLM] lines of this run are already in the report, in full, from the log book.
        private static string WithoutLlmLines(string tail)
        {
            var kept = new StringBuilder(tail.Length);
            foreach (string line in tail.Split('\n'))
                if (!line.Contains(LlmLog.Tag)) kept.Append(line).Append('\n');
            return kept.ToString();
        }

        /// <summary>The end of a log file (file logging is on for every platform in project.godot).</summary>
        private static string LogTail(string path, int bytes)
        {
            try
            {
                if (!File.Exists(path)) return "(no log file at " + path + ")";
                using var stream = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                long start = Math.Max(0, stream.Length - bytes);
                stream.Seek(start, SeekOrigin.Begin);
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return reader.ReadToEnd();
            }
            catch (Exception ex)
            {
                return $"(could not read the log: {ex.GetType().Name}: {ex.Message})";
            }
        }
    }
}
