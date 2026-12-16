using G3MM4.Inference;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    public class OllamaEngineResponseParserTests
    {
        [Test]
        public void ExtractField_ReadsCompactResponseField()
        {
            Assert.AreEqual("hello", Extract("{\"response\":\"hello\",\"done\":true}"));
        }

        [Test]
        public void ExtractField_ReadsSpacedResponseField()
        {
            Assert.AreEqual("hello", Extract("{\"response\": \"hello\", \"done\": true}"));
        }

        [Test]
        public void ExtractField_UnescapesResponseString()
        {
            Assert.AreEqual("line one\nline two", Extract("{\"response\": \"line one\\nline two\"}"));
        }

        [Test]
        public void ExtractField_ReturnsEmptyForMissingField()
        {
            Assert.AreEqual("", Extract("{\"done\": true}"));
        }

        private static string Extract(string json) => OllamaJson.ExtractField(json, "response");
    }
}
