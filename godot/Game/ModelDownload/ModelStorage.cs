using G3MM4.Game.Inference;
using Godot;

namespace G3MM4.Game.ModelDownload
{
    /// <summary>Where the downloaded model lives and how much room is left there.</summary>
    public static class ModelStorage
    {
        public static bool OnDevice => OS.HasFeature("android");

        /// <summary>
        /// The folder <see cref="ModelPathResolver"/> checks first on Android: the app's external
        /// files dir, which needs no storage permission. If Android gives none, user://, which the
        /// resolver checks second. Off the phone (debug runs only), <paramref name="desktopDir"/>.
        /// </summary>
        public static string BaseDir(string desktopDir)
        {
            if (!OnDevice) return ProjectSettings.GlobalizePath(desktopDir);
            return ModelPathResolver.AndroidFilesDir() ?? ProjectSettings.GlobalizePath("user://");
        }

        /// <summary>Free bytes on the volume of <paramref name="dir"/>, or -1 when unknown.</summary>
        public static long FreeBytes(string dir)
        {
            DirAccess.MakeDirRecursiveAbsolute(dir);
            using var access = DirAccess.Open(dir);
            return access == null ? -1 : (long)access.GetSpaceLeft();
        }
    }
}
