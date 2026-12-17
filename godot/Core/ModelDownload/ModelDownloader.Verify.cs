using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

namespace G3MM4.ModelDownload
{
    /// <summary>Hash the finished partial and rename it into place only when it matches.</summary>
    public sealed partial class ModelDownloader
    {
        private const int HashChunkBytes = 1 << 20;

        private ModelDownloadPhase Verify(CancellationToken ct)
        {
            long total = _spec.SizeBytes;
            _snapshot = new ModelDownloadSnapshot { Phase = ModelDownloadPhase.Verifying, Downloaded = total, Total = total };

            string actual;
            try { actual = Hash(_files.PartPath, total, ct); }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                // A hash that cannot finish would fail the same way on every REINTENTAR: start over instead.
                File.Delete(_files.PartPath);
                throw;
            }
            if (!string.Equals(actual, (_spec.Sha256 ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(_files.PartPath);
                return Fail(ModelDownloadFailure.HashMismatch, $"SHA-256 {actual}");
            }

            // A rename in the same folder is atomic: the final name never holds a partial or unchecked file.
            File.Move(_files.PartPath, _files.FinalPath, overwrite: true);
            _files.SetPaused(false);
            return Finish(ModelDownloadPhase.Completed, total);
        }

        private const string EmptySha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

        private static void CheckHashing()
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            string empty = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
            if (empty != EmptySha256) throw new CryptographicException($"SHA-256 self-test gave {empty}");
        }

        private string HashFile(string path, long total, CancellationToken ct)
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, HashChunkBytes);
            var buffer = new byte[HashChunkBytes];
            long read = 0;
            int n;
            while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                sha.AppendData(buffer, 0, n);
                read += n;
                _snapshot = new ModelDownloadSnapshot
                {
                    Phase = ModelDownloadPhase.Verifying,
                    Downloaded = total,
                    Total = total,
                    VerifyFraction = total > 0 ? (float)Math.Min(1.0, (double)read / total) : 1f
                };
            }
            return Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
        }
    }
}
