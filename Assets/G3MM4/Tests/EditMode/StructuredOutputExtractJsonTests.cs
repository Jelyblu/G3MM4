using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>StructuredOutputRetryLoop.ExtractJsonObject</c>.
    /// This helper is called on every LLM response that failed native
    /// grammar-constrained decoding — small models often wrap JSON in
    /// markdown fences or prepose "Here's your JSON:" prose. The parser
    /// must isolate the first balanced object regardless of surrounding
    /// noise. These tests lock those tolerances.
    /// </summary>
    public class StructuredOutputExtractJsonTests
    {
        [Test]
        public void Extract_ReturnsCompactObject()
        {
            Assert.AreEqual("{\"a\":1}", Extract("{\"a\":1}"));
        }

        [Test]
        public void Extract_StripsLeadingProse()
        {
            Assert.AreEqual("{\"npc_dialogue\":\"hi\"}",
                Extract("Sure, here you go:\n{\"npc_dialogue\":\"hi\"}"));
        }

        [Test]
        public void Extract_StripsTrailingProse()
        {
            Assert.AreEqual("{\"tension_level\":0.2}",
                Extract("{\"tension_level\":0.2}\nHope that helps."));
        }

        [Test]
        public void Extract_StripsMarkdownCodeFences()
        {
            Assert.AreEqual("{\"key\":\"value\"}",
                Extract("```json\n{\"key\":\"value\"}\n```"));
        }

        [Test]
        public void Extract_HandlesNestedObjects()
        {
            Assert.AreEqual(
                "{\"outer\":{\"inner\":\"value\"}}",
                Extract("noise {\"outer\":{\"inner\":\"value\"}} more noise"));
        }

        [Test]
        public void Extract_HandlesDeeplyNestedObjects()
        {
            Assert.AreEqual(
                "{\"a\":{\"b\":{\"c\":1}}}",
                Extract("{\"a\":{\"b\":{\"c\":1}}}"));
        }

        [Test]
        public void Extract_IgnoresBracesInsideStrings()
        {
            // The parser must not confuse '{' inside a string value with an
            // opening brace — otherwise it stops counting depth too early.
            Assert.AreEqual(
                "{\"text\":\"has { in it\"}",
                Extract("{\"text\":\"has { in it\"}"));
        }

        [Test]
        public void Extract_HandlesEscapedQuotesInsideStrings()
        {
            Assert.AreEqual(
                "{\"quote\":\"she said \\\"hi\\\"\"}",
                Extract("{\"quote\":\"she said \\\"hi\\\"\"}"));
        }

        [Test]
        public void Extract_ReturnsNullWhenNoObject()
        {
            Assert.IsNull(Extract("just plain text, no braces here"));
        }

        [Test]
        public void Extract_ReturnsNullForUnbalancedObject()
        {
            // Missing closing brace — depth never returns to 0.
            Assert.IsNull(Extract("{\"a\":\"b\", \"c\":\"d\""));
        }

        [Test]
        public void Extract_ReturnsNullForEmptyString()
        {
            Assert.IsNull(Extract(""));
        }

        [Test]
        public void Extract_ReturnsNullForNull()
        {
            Assert.IsNull(Extract(null));
        }

        [Test]
        public void Extract_ReturnsFirstOfMultipleObjects()
        {
            // When the model dumps two JSON payloads, we take the first
            // balanced one and stop — retry loop will re-prompt otherwise.
            Assert.AreEqual(
                "{\"first\":1}",
                Extract("{\"first\":1}{\"second\":2}"));
        }

        // ── BuildAugmentedPrompt tests ───────────────────────────────────

        [Test]
        public void BuildAugmented_IncludesSchemaAndTask()
        {
            string result = BuildAugmented(
                userPrompt: "Answer the player.",
                jsonSchema: "{ \"type\": \"object\" }",
                previousError: null, previousRaw: null);

            StringAssert.Contains("Respond with ONLY a single JSON object", result);
            StringAssert.Contains("Schema:", result);
            StringAssert.Contains("{ \"type\": \"object\" }", result);
            StringAssert.Contains("Task:", result);
            StringAssert.Contains("Answer the player.", result);
        }

        [Test]
        public void BuildAugmented_OmitsRetryHintOnFirstAttempt()
        {
            string result = BuildAugmented(
                userPrompt: "Answer.", jsonSchema: "{}",
                previousError: null, previousRaw: null);
            StringAssert.DoesNotContain("Your previous response failed to parse", result);
        }

        [Test]
        public void BuildAugmented_IncludesPreviousErrorContext()
        {
            string result = BuildAugmented(
                userPrompt: "Answer.", jsonSchema: "{}",
                previousError: "Unexpected token",
                previousRaw: "{\"broken\": ]");

            StringAssert.Contains("Your previous response failed to parse", result);
            StringAssert.Contains("Error: Unexpected token", result);
            StringAssert.Contains("{\"broken\": ]", result);
            StringAssert.Contains("Try again, outputting ONLY valid JSON", result);
        }

        // ── Reflection helpers ────────────────────────────────────────────

        private static string Extract(string raw)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Inference.Runtime.StructuredOutputRetryLoop");
            MethodInfo method = type.GetMethod("ExtractJsonObject",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method,
                "StructuredOutputRetryLoop.ExtractJsonObject should exist.");
            return (string)method.Invoke(null, new object[] { raw });
        }

        private static string BuildAugmented(
            string userPrompt, string jsonSchema, string previousError, string previousRaw)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Inference.Runtime.StructuredOutputRetryLoop");
            MethodInfo method = type.GetMethod("BuildAugmentedPrompt",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method,
                "StructuredOutputRetryLoop.BuildAugmentedPrompt should exist.");
            return (string)method.Invoke(null,
                new object[] { userPrompt, jsonSchema, previousError, previousRaw });
        }
    }
}
