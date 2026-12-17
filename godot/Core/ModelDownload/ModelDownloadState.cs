namespace G3MM4.ModelDownload
{
    public enum ModelDownloadPhase
    {
        Idle,
        Connecting,
        Downloading,
        WaitingToRetry,
        Verifying,
        Completed,
        Failed,
        /// <summary>Cancelled by the player or the scene; the partial file is kept.</summary>
        Stopped
    }

    public enum ModelDownloadFailure
    {
        None,
        /// <summary>The finished file's SHA-256 did not match; it was deleted.</summary>
        HashMismatch,
        /// <summary>The server offers a file of another size than the pinned one.</summary>
        ServerChanged,
        HttpError,
        /// <summary>Too many network failures in a row without progress.</summary>
        NetworkGaveUp,
        /// <summary>Writing, reading or renaming on the device failed (full disk, permissions).</summary>
        Storage,
        /// <summary>Anything else (e.g. the SHA-256 provider missing on a device); Error names it.</summary>
        Unexpected
    }

    /// <summary>Immutable picture of a download, published from the worker thread and read by the UI.</summary>
    public sealed class ModelDownloadSnapshot
    {
        public static readonly ModelDownloadSnapshot Idle = new ModelDownloadSnapshot();

        public ModelDownloadPhase Phase { get; init; } = ModelDownloadPhase.Idle;
        public ModelDownloadFailure Failure { get; init; }
        public long Downloaded { get; init; }
        public long Total { get; init; }
        /// <summary>Negative while unknown.</summary>
        public double BytesPerSecond { get; init; } = -1;
        /// <summary>Negative while unknown.</summary>
        public double EtaSeconds { get; init; } = -1;
        /// <summary>Failed attempts in a row (WaitingToRetry).</summary>
        public int Attempt { get; init; }
        public double RetryInSeconds { get; init; }
        /// <summary>0..1 while hashing.</summary>
        public float VerifyFraction { get; init; }
        public string Error { get; init; }

        public float Fraction => Total > 0 ? (float)System.Math.Min(1.0, (double)Downloaded / Total) : 0f;
    }
}
