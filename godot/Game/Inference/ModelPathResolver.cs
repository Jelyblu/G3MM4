using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Port of Unity's <c>StreamingAssetsResolver</c>. Turns a relative model path into a real
    /// file the native runtime can open:
    /// <list type="number">
    /// <item>on Android, the app's external files folder (Unity's persistentDataPath), where the
    /// first-launch download (ModelDownloadPanel) or <c>adb push</c> leaves it;</item>
    /// <item>user://&lt;path&gt; if present (a model already extracted);</item>
    /// <item>res://&lt;path&gt; on disk when running from the editor;</item>
    /// <item>otherwise res:// lives inside the APK/PCK, so it is copied to user:// once.</item>
    /// </list>
    /// Progress goes from 0 to 0.4, the first part of the whole model load.
    /// </summary>
    public static class ModelPathResolver
    {
        private const int ChunkBytes = 4 * 1024 * 1024;

        public static async Task<string> ResolveAsync(string relativePath, IProgress<float> progress, CancellationToken ct)
        {
            string userPath = "user://" + relativePath;
            string resPath = "res://" + relativePath;

            string pushed = AndroidExternalPath(relativePath);
            if (pushed != null && File.Exists(pushed))
            {
                progress?.Report(0.4f);
                return pushed;
            }

            if (Godot.FileAccess.FileExists(userPath))
            {
                progress?.Report(0.4f);
                return ProjectSettings.GlobalizePath(userPath);
            }

            if (!Godot.FileAccess.FileExists(resPath))
                throw new FileNotFoundException(
                    $"Model file not found in res:// or user://{(pushed != null ? " or " + pushed : "")}: {relativePath}", resPath);

            if (OS.HasFeature("editor"))
            {
                progress?.Report(0.4f);
                return ProjectSettings.GlobalizePath(resPath);
            }

            string destPath = ProjectSettings.GlobalizePath(userPath);
            // The worker copies; this thread polls its progress, as Unity polled the web request.
            var copied = new CopyProgress();
            Task copy = Task.Run(() => Copy(resPath, destPath, copied, ct), ct);
            while (!copy.IsCompleted)
            {
                progress?.Report(0.4f * copied.Fraction);
                await Task.WhenAny(copy, Task.Delay(50));
            }
            await copy;
            progress?.Report(0.4f);
            return destPath;
        }

        // Godot's non-shared system dirs are subfolders of getExternalFilesDir, so their parent is
        // that folder; the app reads and writes it without any storage permission.
        private static string AndroidExternalPath(string relativePath)
        {
            string filesDir = AndroidFilesDir();
            return filesDir == null ? null : Path.Combine(filesDir, relativePath);
        }

        /// <summary>/sdcard/Android/data/&lt;package&gt;/files on Android, else null. The model download writes here.</summary>
        public static string AndroidFilesDir()
        {
            if (!OS.HasFeature("android")) return null;
            string documents = OS.GetSystemDir(OS.SystemDir.Documents, sharedStorage: false);
            string filesDir = string.IsNullOrEmpty(documents) ? null : Path.GetDirectoryName(documents.TrimEnd('/'));
            return string.IsNullOrEmpty(filesDir) ? null : filesDir;
        }

        // Off the main thread, like Unity's UnityWebRequest + DownloadHandlerFile, so a 2.6 GB
        // model does not hitch hundreds of frames. Leaves no half-written model behind.
        private static void Copy(string resPath, string destPath, CopyProgress copied, CancellationToken ct)
        {
            string destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir)) Directory.CreateDirectory(destDir);
            string partial = destPath + ".part";

            try
            {
                using (var source = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Read))
                {
                    if (source == null)
                        throw new FileNotFoundException(
                            $"Failed to extract model from the package: {Godot.FileAccess.GetOpenError()}", resPath);

                    using var dest = new FileStream(partial, FileMode.Create, System.IO.FileAccess.Write);
                    ulong length = source.GetLength();
                    while (source.GetPosition() < length)
                    {
                        ct.ThrowIfCancellationRequested();
                        byte[] chunk = source.GetBuffer(ChunkBytes);
                        // An empty chunk would never advance the position: fail instead of looping.
                        if (chunk.Length == 0 || source.GetError() != Error.Ok && source.GetError() != Error.FileEof)
                            throw new IOException(
                                $"Failed to extract model from the package: read error {source.GetError()} at byte {source.GetPosition()} of {length}");
                        dest.Write(chunk, 0, chunk.Length);
                        copied.Fraction = (float)source.GetPosition() / length;
                    }
                }
                File.Move(partial, destPath, overwrite: true);
            }
            catch
            {
                if (File.Exists(partial)) File.Delete(partial);
                throw;
            }
        }

        private sealed class CopyProgress
        {
            private volatile float _fraction;
            public float Fraction { get => _fraction; set => _fraction = value; }
        }
    }
}
