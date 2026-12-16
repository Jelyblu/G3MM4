using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Resolves a StreamingAssets-relative path to a filesystem path the
    /// native runtime can open. On Android, StreamingAssets lives inside the
    /// APK (accessible only via <see cref="UnityWebRequest"/>) so we copy it
    /// to <see cref="Application.persistentDataPath"/> on first use; on any
    /// other platform the file is already on disk.
    /// </summary>
    public static class StreamingAssetsResolver
    {
        /// <summary>
        /// Copy-if-needed + return the absolute path. The <paramref name="progress"/>
        /// reporter is driven from 0 → 0.4 (this stage is the first ~40% of the
        /// full model-load progress).
        /// </summary>
        public static async Task<string> ResolveAsync(
            string relativePath,
            IProgress<float> progress,
            CancellationToken ct)
        {
            string streamingPath = Path.Combine(Application.streamingAssetsPath, relativePath);

#if UNITY_ANDROID && !UNITY_EDITOR
            string destPath = Path.Combine(Application.persistentDataPath, relativePath);

            if (File.Exists(destPath))
            {
                progress?.Report(0.4f);
                return destPath;
            }

            string destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir))
                Directory.CreateDirectory(destDir);

            using (var request = UnityWebRequest.Get(streamingPath))
            {
                request.downloadHandler = new DownloadHandlerFile(destPath) { removeFileOnAbort = true };
                var op = request.SendWebRequest();

                while (!op.isDone)
                {
                    ct.ThrowIfCancellationRequested();
                    progress?.Report(op.progress * 0.4f);
                    await Task.Yield();
                }

                if (request.result != UnityWebRequest.Result.Success)
                    throw new FileNotFoundException(
                        $"Failed to extract model from APK: {request.error}", streamingPath);
            }

            progress?.Report(0.4f);
            return destPath;
#else
            await Task.CompletedTask; // keep signature async

            if (!File.Exists(streamingPath))
                throw new FileNotFoundException(
                    $"Model file not found in StreamingAssets: {relativePath}", streamingPath);

            progress?.Report(0.4f);
            return streamingPath;
#endif
        }
    }
}
