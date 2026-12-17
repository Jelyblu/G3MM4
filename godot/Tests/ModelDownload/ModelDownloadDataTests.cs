using System.IO;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.ModelDownload
{
    public class ModelDownloadDataTests
    {
        [Test]
        public void The_download_lands_where_GemmaEngine_loads_from()
        {
            var config = TresFile.Load("ModelDownload/GemmaModelDownload.tres");
            string engineScene = File.ReadAllText(Path.Combine(TresFile.DataRoot(), "..", "Scenes", "System", "GemmaEngine.tscn"));
            StringAssert.Contains($"AndroidModelFileName = \"{config.String("RelativePath")}\"", engineScene);
        }

        [Test]
        public void The_pinned_model_has_a_size_a_sha256_and_a_commit_url()
        {
            var config = TresFile.Load("ModelDownload/GemmaModelDownload.tres");
            Assert.AreEqual(2_481_831_936L, config.Long("SizeBytes"));
            Assert.That(config.String("Sha256"), Does.Match("^[0-9a-f]{64}$"));
            Assert.That(config.String("Url"), Does.Match("/resolve/[0-9a-f]{40}/"));
        }
    }
}
