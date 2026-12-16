using G3MM4.Prompts;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary><c>PromptAsset.BuildRaw</c>: few-shots before the template.</summary>
    public class PromptRawBuilderTests
    {
        [Test]
        public void NoFewShots_ReturnsTemplate() =>
            Assert.AreEqual("T {NPC}", PromptRawBuilder.Build("T {NPC}", null));

        [Test]
        public void NullTemplate_ReturnsEmpty() =>
            Assert.AreEqual("", PromptRawBuilder.Build(null, new string[0]));

        [Test]
        public void FewShots_AreTrimmed_BlankOnesSkipped_EachFollowedByEmptyLine() =>
            Assert.AreEqual("A\n\nB\n\nT", PromptRawBuilder.Build("T", new[] { "  A ", "   ", null, "B" }));
    }
}
