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
    /// <item>user://&lt;path&gt; if present (a model pushed to the phone, or already extracted);</item>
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

            if (Godot.FileAccess.FileExists(userPath))
            {
                progress?.Report(0.4f);
                return ProjectSettings.GlobalizePath(userPath);
            }

            if (!Godot.FileAccess.FileExists(resPath))
                throw new FileNotFoundException(
                    $"Model file not found in res:// or user://: {relativePath}", resPath);

            if (OS.HasFeature("editor"))
            {
                progress?.Report(0.4f);
                return ProjectSettings.GlobalizePath(resPath);
            }

            string destPath = ProjectSettings.GlobalizePath(userPath);
            await CopyAsync(resPath, destPath, progress, ct);
            progress?.Report(0.4f);
            return destPath;
        }

        // Runs on the main thread a chunk per frame, like Unity's UnityWebRequest loop, and leaves
        // no half-written model behind if it fails or is cancelled.
        private static async Task CopyAsync(string resPath, string destPath, IProgress<float> progress, CancellationToken ct)
        {
            string destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir)) Directory.CreateDirectory(destDir);
            string partial = destPath + ".part";

            try
            {
                using (var source = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Read))
                using (var dest = new FileStream(partial, FileMode.Create, System.IO.FileAccess.Write))
                {
                    if (source == null)
                        throw new FileNotFoundException(
                            $"Failed to extract model from the package: {Godot.FileAccess.GetOpenError()}", resPath);

                    ulong length = source.GetLength();
                    while (source.GetPosition() < length)
                    {
                        ct.ThrowIfCancellationRequested();
                        byte[] chunk = source.GetBuffer(ChunkBytes);
                        dest.Write(chunk, 0, chunk.Length);
                        progress?.Report(length == 0 ? 0f : 0.4f * source.GetPosition() / length);
                        await Task.Yield();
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
    }
}
