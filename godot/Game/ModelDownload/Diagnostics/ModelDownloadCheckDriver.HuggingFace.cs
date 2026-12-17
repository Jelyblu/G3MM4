using System.IO;
using System.Threading;
using G3MM4.ModelDownload;
using Godot;

namespace G3MM4.Game.ModelDownload.Diagnostics
{
    /// <summary>
    /// The one check against the real host: a ranged read of 3 MB of the pinned model through the
    /// same HTTPClient source the phone uses (TLS, the redirect to the CDN, 206 and Content-Range).
    /// </summary>
    public partial class ModelDownloadCheckDriver
    {
        private const long HfOffset = 1_000_000, HfBytes = 3_000_000;

        private bool HuggingFaceRangeCheck(string outPath)
        {
            var config = Panel.Config;
            var http = new GodotRangeHttpSource();
            string url = config.Url;
            IHttpRangeResponse response = null;
            for (int hop = 0; hop < 5; hop++)
            {
                response = http.Open(url, HfOffset, CancellationToken.None);
                GD.Print($"{Tag} {response.StatusCode} from {new System.Uri(url).Host}");
                if (!HttpHeaderLines.IsRedirect(response.StatusCode)) break;
                url = HttpHeaderLines.ResolveRedirect(url, response.Header("Location"));
                response.Dispose();
            }
            using (response)
            {
                string range = response.Header("Content-Range");
                bool ok = Check(response.StatusCode == 206, "Hugging Face answers the Range with 206")
                    & Check(RangeResponseRules.Decide(HfOffset, response.StatusCode, range, -1, config.SizeBytes).Kind == RangeDecisionKind.Append,
                        $"Content-Range '{range}' matches the pinned size {config.SizeBytes}");
                using var file = new FileStream(outPath, FileMode.Create);
                while (file.Length < HfBytes)
                {
                    byte[] chunk = response.ReadChunk(CancellationToken.None);
                    if (chunk.Length == 0) break;
                    file.Write(chunk, 0, (int)System.Math.Min(chunk.Length, HfBytes - file.Length));
                }
                return ok & Check(file.Length == HfBytes, $"read {file.Length} bytes from byte {HfOffset}");
            }
        }
    }
}
