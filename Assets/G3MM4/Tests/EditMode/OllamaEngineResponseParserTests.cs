using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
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

        private static string Extract(string json)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Inference.Runtime.OllamaJson");
            MethodInfo method = type.GetMethod(
                "ExtractField",
                BindingFlags.Static | BindingFlags.Public);

            Assert.NotNull(method, "OllamaJson.ExtractField should exist.");
            return (string)method.Invoke(null, new object[] { json, "response" });
        }
    }
}
