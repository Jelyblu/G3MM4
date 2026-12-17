using System.IO;

namespace G3MM4.ModelDownload
{
    public enum ResumePlan
    {
        /// <summary>No usable partial: download from byte 0.</summary>
        StartFresh,
        /// <summary>Continue the partial from its current size.</summary>
        Resume,
        /// <summary>The partial already has every byte: only the hash is missing.</summary>
        VerifyOnly,
        /// <summary>The partial is larger than the file can be: delete it, then start fresh.</summary>
        DiscardOversized
    }

    /// <summary>
    /// The three files of a download in one folder: the final model, its <c>.part</c> and a
    /// <c>.paused</c> marker left when the player pauses (so the next launch asks before resuming
    /// instead of spending mobile data on its own).
    /// </summary>
    public sealed class ModelFiles
    {
        public ModelFiles(string baseDir, string relativePath)
        {
            FinalPath = Path.GetFullPath(Path.Combine(baseDir, relativePath));
            PartPath = FinalPath + ".part";
            PausedMarkerPath = FinalPath + ".paused";
        }

        public string FinalPath { get; }
        public string PartPath { get; }
        public string PausedMarkerPath { get; }
        public string Directory => Path.GetDirectoryName(FinalPath);

        /// <summary>
        /// Installed means the final file has the pinned size. It was hashed once before the rename
        /// that created it, so a launch does not rehash 2.5 GB; a model copied by hand with the
        /// right size is trusted too.
        /// </summary>
        public bool IsInstalled(long expectedSize) => SizeOf(FinalPath) == expectedSize;

        public long PartBytes => System.Math.Max(0, SizeOf(PartPath));
        public bool HasPartial => File.Exists(PartPath);
        public bool IsPaused => File.Exists(PausedMarkerPath);

        public static ResumePlan Plan(long partBytes, long expectedSize)
        {
            if (partBytes <= 0) return ResumePlan.StartFresh;
            if (partBytes > expectedSize) return ResumePlan.DiscardOversized;
            return partBytes == expectedSize ? ResumePlan.VerifyOnly : ResumePlan.Resume;
        }

        /// <summary>Bytes the device must have free to finish: what is missing plus a margin.</summary>
        public static long BytesNeeded(long expectedSize, long partBytes, long margin) =>
            System.Math.Max(0, expectedSize - System.Math.Clamp(partBytes, 0, expectedSize)) + System.Math.Max(0, margin);

        public void SetPaused(bool paused)
        {
            if (!paused) { DeleteIfPresent(PausedMarkerPath); return; }
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(PausedMarkerPath, "paused");
        }

        public void DeletePartial()
        {
            DeleteIfPresent(PartPath);
            DeleteIfPresent(PausedMarkerPath);
        }

        private static void DeleteIfPresent(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        private static long SizeOf(string path)
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length : -1;
        }
    }
}
