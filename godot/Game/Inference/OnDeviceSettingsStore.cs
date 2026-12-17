using System;
using System.IO;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Reads and writes <see cref="OnDeviceSettings"/> as a small ConfigFile text (user://llm/settings.cfg),
    /// replaced atomically. A missing or unreadable file gives the defaults: losing it only means
    /// trying GPU again, never a game that cannot start.
    /// </summary>
    public static class OnDeviceSettingsStore
    {
        private const string Section = "llm";

        public static OnDeviceSettings Load(string path)
        {
            var settings = new OnDeviceSettings();
            try
            {
                if (!File.Exists(path)) return settings;
                using var file = new ConfigFile();
                if (file.Parse(File.ReadAllText(path)) != Error.Ok) return settings;
                settings.PlayerBackend = file.GetValue(Section, "backend", "auto").AsString() == "cpu" ? AccelerationBackend.CPU : AccelerationBackend.Auto;
                string blocked = file.GetValue(Section, "gpu_blocked", "").AsString();
                settings.GpuBlockedReason = string.IsNullOrEmpty(blocked) ? null : blocked;
                settings.CrashedPreloads = file.GetValue(Section, "crashed_preloads", 0).AsInt32();
            }
            catch (Exception ex)
            {
                LlmLog.Info($"settings: could not read {path}: {ex.Message}");
            }
            return settings;
        }

        public static void Save(OnDeviceSettings settings, string path)
        {
            try
            {
                using var file = new ConfigFile();
                file.SetValue(Section, "backend", settings.PlayerBackend == AccelerationBackend.CPU ? "cpu" : "auto");
                file.SetValue(Section, "gpu_blocked", settings.GpuBlockedReason ?? "");
                file.SetValue(Section, "crashed_preloads", settings.CrashedPreloads);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, file.EncodeToText());
                File.Move(tmp, path, overwrite: true);
            }
            catch (Exception ex)
            {
                LlmLog.Info($"settings: could not write {path}: {ex.Message}");
            }
        }
    }
}
