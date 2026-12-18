using Godot;

namespace G3MM4.Addons.MobileSim
{
    /// <summary>
    /// The per-developer on/off switch, in user://. The editor and the game run with the same
    /// user:// folder, so the editor's menu writes what the next run reads.
    /// </summary>
    public static class MobileSimSettings
    {
        public const string FilePath = "user://mobile_sim.cfg";
        private const string Section = "mobile_sim";
        private const string Key = "enabled";

        public static bool IsEnabled()
        {
            var cfg = new ConfigFile();
            return cfg.Load(FilePath) == Error.Ok && cfg.GetValue(Section, Key, false).AsBool();
        }

        public static bool SetEnabled(bool enabled)
        {
            var cfg = new ConfigFile();
            cfg.Load(FilePath);
            cfg.SetValue(Section, Key, enabled);
            string temp = FilePath + ".tmp";
            var err = cfg.Save(temp);
            if (err == Error.Ok) err = DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(temp), ProjectSettings.GlobalizePath(FilePath));
            if (err != Error.Ok) GD.PushError($"[MobileSim] Could not save {FilePath}: {err}");
            return err == Error.Ok;
        }
    }
}
