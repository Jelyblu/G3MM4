using G3MM4.ModelDownload;
using Godot;

namespace G3MM4.Game.ModelDownload.Data
{
    /// <summary>
    /// The on-device model the phone downloads on first launch. The URL is pinned to a commit of
    /// the Hugging Face repo, so size and SHA-256 describe exactly one file; change the three together.
    /// RelativePath must match OnDeviceModel.ModelFile (Scenes/System/OnDeviceModel.tscn), which is where the engine looks.
    /// </summary>
    [GlobalClass]
    public partial class ModelDownloadConfig : Resource, IModelDownloadSpec
    {
        [Export] public string Url { get; set; } = "";
        [Export] public string RelativePath { get; set; } = "Models/gemma-4-E2B-it.litertlm";
        [Export] public long SizeBytes { get; set; }
        [Export] public string Sha256 { get; set; } = "";

        /// <summary>Free space kept on top of the bytes still missing, so the phone is not left full.</summary>
        [Export] public long FreeSpaceMarginBytes { get; set; } = 200_000_000;

        /// <summary>Failed attempts in a row (no byte received) before the screen offers REINTENTAR.</summary>
        [Export] public int MaxRetries { get; set; } = 8;

        /// <summary>A copy with another URL, size and hash: the check scene points it at a local server.</summary>
        public ModelDownloadConfig With(string url, long sizeBytes, string sha256, string relativePath = null) => new ModelDownloadConfig
        {
            Url = url,
            RelativePath = relativePath ?? RelativePath,
            SizeBytes = sizeBytes,
            Sha256 = sha256,
            FreeSpaceMarginBytes = FreeSpaceMarginBytes,
            MaxRetries = MaxRetries
        };
    }
}
