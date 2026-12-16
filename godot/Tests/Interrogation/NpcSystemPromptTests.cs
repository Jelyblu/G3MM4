using G3MM4.Interrogation;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary><c>NPCProfile.SystemPrompt</c>: the prompt asset wins only when it has a template.</summary>
    public class NpcSystemPromptTests
    {
        [Test]
        public void PrefersPromptAsset_WithFewShots() =>
            Assert.AreEqual("shot\n\nasset", NpcSystemPrompt.Resolve(
                new FakePromptAsset { Template = "asset", FewShots = new[] { "shot" } }, "legacy"));

        [Test]
        public void FallsBackToLegacy_WhenAssetTemplateIsBlank() =>
            Assert.AreEqual("legacy", NpcSystemPrompt.Resolve(new FakePromptAsset { Template = "  " }, "legacy"));

        [Test]
        public void FallsBackToLegacy_WhenNoAsset() =>
            Assert.AreEqual("legacy", NpcSystemPrompt.Resolve(null, "legacy"));
    }
}
