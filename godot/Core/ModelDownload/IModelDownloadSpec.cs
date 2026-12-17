namespace G3MM4.ModelDownload
{
    /// <summary>
    /// What to download and where it goes: the designer-editable ModelDownloadConfig resource
    /// implements it. The URL is pinned to a commit, so size and hash describe exactly one file.
    /// </summary>
    public interface IModelDownloadSpec
    {
        string Url { get; }
        /// <summary>Path under the models base folder, e.g. Models/gemma-4-E2B-it.litertlm.</summary>
        string RelativePath { get; }
        long SizeBytes { get; }
        /// <summary>Lowercase or uppercase hex SHA-256 of the whole file.</summary>
        string Sha256 { get; }
        /// <summary>Space kept free on top of the bytes still to download.</summary>
        long FreeSpaceMarginBytes { get; }
        /// <summary>Consecutive failed attempts without progress before giving up.</summary>
        int MaxRetries { get; }
    }

    /// <summary>Plain spec for tests and for overriding the resource at runtime.</summary>
    public sealed class ModelDownloadSpec : IModelDownloadSpec
    {
        public string Url { get; set; }
        public string RelativePath { get; set; }
        public long SizeBytes { get; set; }
        public string Sha256 { get; set; }
        public long FreeSpaceMarginBytes { get; set; }
        public int MaxRetries { get; set; } = 8;
    }
}
