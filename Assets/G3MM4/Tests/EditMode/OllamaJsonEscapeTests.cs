using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>OllamaJson.Escape</c>. The escape function
    /// hand-rolls JSON string escaping to avoid pulling Newtonsoft or
    /// System.Text.Json into the runtime; these tests lock the required
    /// escape sequences so a future "simplification" can't break the
    /// on-device HTTP protocol.
    /// </summary>
    public class OllamaJsonEscapeTests
    {
        [Test]
        public void Escape_PassesPlainAsciiThrough()
        {
            Assert.AreEqual("hello world", Escape("hello world"));
        }

        [Test]
        public void Escape_EscapesDoubleQuote()
        {
            Assert.AreEqual("she said \\\"hi\\\"", Escape("she said \"hi\""));
        }

        [Test]
        public void Escape_EscapesBackslash()
        {
            Assert.AreEqual("path\\\\to\\\\file", Escape("path\\to\\file"));
        }

        [Test]
        public void Escape_EscapesNewlineAndCarriageReturn()
        {
            Assert.AreEqual("line1\\nline2", Escape("line1\nline2"));
            Assert.AreEqual("line1\\rline2", Escape("line1\rline2"));
        }

        [Test]
        public void Escape_EscapesTabAndFormFeed()
        {
            Assert.AreEqual("col1\\tcol2", Escape("col1\tcol2"));
            Assert.AreEqual("page\\fbreak", Escape("page\fbreak"));
        }

        [Test]
        public void Escape_EscapesBackspace()
        {
            Assert.AreEqual("del\\bete", Escape("del\bete"));
        }

        [Test]
        public void Escape_EscapesLowControlCharacterAsUnicodeHex()
        {
            // 0x01 is a low control char — must be , not raw or missing.
            Assert.AreEqual("safe\\u0001chars", Escape("safechars"));
        }

        [Test]
        public void Escape_LeavesUnicodePrintableAsIs()
        {
            // ñ, á, é are >= 0x20 — no escaping needed.
            Assert.AreEqual("informació", Escape("informació"));
            Assert.AreEqual("señal roja", Escape("señal roja"));
        }

        [Test]
        public void Escape_ReturnsEmptyForNull()
        {
            Assert.AreEqual("", Escape(null));
        }

        [Test]
        public void Escape_ReturnsEmptyForEmpty()
        {
            Assert.AreEqual("", Escape(""));
        }

        [Test]
        public void Escape_HandlesMixedContent()
        {
            Assert.AreEqual(
                "line\\n\\\"quoted\\\"\\ttab",
                Escape("line\n\"quoted\"\ttab"));
        }

        // ── Reflection helper ────────────────────────────────────────────

        private static string Escape(string s)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Inference.Runtime.OllamaJson");
            MethodInfo method = type.GetMethod("Escape",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method, "OllamaJson.Escape should exist.");
            return (string)method.Invoke(null, new object[] { s });
        }
    }
}
