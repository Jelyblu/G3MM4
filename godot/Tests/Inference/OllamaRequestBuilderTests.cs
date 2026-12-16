using System.Text.Json;
using G3MM4.Inference;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>The request bodies must stay byte-identical to the Unity build's.</summary>
    public class OllamaRequestBuilderTests
    {
        [Test]
        public void BuildGenerate_MatchesUnityBody()
        {
            string body = OllamaRequestBuilder.BuildGenerate("gemma4:e2b", "Hi \"there\"", stream: true, InferenceConfig.Default);
            Assert.AreEqual(
                "{\"model\":\"gemma4:e2b\",\"prompt\":\"Hi \\\"there\\\"\",\"stream\":true," +
                "\"options\":{\"temperature\":0.8,\"top_k\":40,\"num_predict\":2048}}",
                body);
        }

        [Test]
        public void BuildGenerate_AddsSeedOnlyWhenSet()
        {
            var config = InferenceConfig.Default;
            config.RandomSeed = 7;
            StringAssert.Contains(",\"seed\":7}", OllamaRequestBuilder.BuildGenerate("m", "p", false, config));
            StringAssert.DoesNotContain("seed", OllamaRequestBuilder.BuildGenerate("m", "p", false, InferenceConfig.Default));
        }

        [Test]
        public void BuildStructured_EmbedsSchemaAsObject()
        {
            const string schema = "{\"type\":\"object\",\"properties\":{\"a\":{\"type\":\"string\"}}}";
            string body = OllamaRequestBuilder.BuildStructured("m", "p", schema, InferenceConfig.Default);
            using var doc = JsonDocument.Parse(body);
            Assert.AreEqual(JsonValueKind.Object, doc.RootElement.GetProperty("format").ValueKind);
            Assert.IsFalse(doc.RootElement.GetProperty("stream").GetBoolean());
        }

        [Test]
        public void ShouldFallback_OnlyForMissingFormatVocabulary()
        {
            Assert.IsTrue(OllamaErrors.ShouldFallbackFromStructuredFormatError(
                "{\"error\":\"failed to load model vocabulary required for format\"}"));
            Assert.IsFalse(OllamaErrors.ShouldFallbackFromStructuredFormatError("{\"error\":\"model not found\"}"));
            Assert.IsFalse(OllamaErrors.ShouldFallbackFromStructuredFormatError(""));
        }
    }
}
