using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>PromptTemplateRenderer.Render</c>. Uses
    /// reflection via <see cref="TestTypeLookup"/> so this test assembly
    /// doesn't need a direct reference to the runtime code — same pattern
    /// as <c>OllamaEngineResponseParserTests</c>.
    ///
    /// The renderer is deliberately tolerant of malformed input so the LLM
    /// still sees something useful when a substitution is missing; the
    /// tests below encode that tolerance as a contract.
    /// </summary>
    public class PromptTemplateRendererTests
    {
        [Test]
        public void Render_SubstitutesSinglePlaceholder()
        {
            var subs = new Dictionary<string, string> { { "NPC", "Kaito" } };
            Assert.AreEqual(
                "You are Kaito, a hostile informant.",
                Render("You are {NPC}, a hostile informant.", subs));
        }

        [Test]
        public void Render_SubstitutesMultiplePlaceholders()
        {
            var subs = new Dictionary<string, string>
            {
                { "NPC", "Aegis-7" },
                { "TOPIC", "room 404 access" }
            };
            Assert.AreEqual(
                "You are Aegis-7. Player asks about room 404 access.",
                Render("You are {NPC}. Player asks about {TOPIC}.", subs));
        }

        [Test]
        public void Render_LeavesMissingPlaceholderInPlace()
        {
            // Deliberate: when a placeholder isn't provided, the model
            // sees {NAME} literally — easier to spot in bug reports than
            // a silently-empty substitution.
            var subs = new Dictionary<string, string> { { "NPC", "Kaito" } };
            Assert.AreEqual(
                "Hi {UNKNOWN}, from Kaito.",
                Render("Hi {UNKNOWN}, from {NPC}.", subs));
        }

        [Test]
        public void Render_IgnoresUnusedSubstitutions()
        {
            var subs = new Dictionary<string, string>
            {
                { "NPC", "Kaito" },
                { "UNUSED", "should not appear" }
            };
            Assert.AreEqual("Hello Kaito.", Render("Hello {NPC}.", subs));
        }

        [Test]
        public void Render_HandlesConsecutivePlaceholders()
        {
            var subs = new Dictionary<string, string>
            {
                { "A", "one" },
                { "B", "two" }
            };
            Assert.AreEqual("onetwo", Render("{A}{B}", subs));
        }

        [Test]
        public void Render_ReturnsEmptyForNullTemplate()
        {
            Assert.AreEqual("", Render(null, new Dictionary<string, string>()));
        }

        [Test]
        public void Render_ReturnsTemplateWhenSubstitutionsNull()
        {
            Assert.AreEqual("Hello {NPC}.", Render("Hello {NPC}.", null));
        }

        [Test]
        public void Render_ReturnsTemplateWhenSubstitutionsEmpty()
        {
            Assert.AreEqual("Hello {NPC}.",
                Render("Hello {NPC}.", new Dictionary<string, string>()));
        }

        [Test]
        public void Render_HandlesPlaceholderAtStartAndEnd()
        {
            var subs = new Dictionary<string, string>
            {
                { "GREETING", "Hi" },
                { "NAME", "Kaito" }
            };
            Assert.AreEqual(
                "Hi, my name is Kaito",
                Render("{GREETING}, my name is {NAME}", subs));
        }

        // ── Reflection helper ────────────────────────────────────────────

        private static string Render(string template, IReadOnlyDictionary<string, string> substitutions)
        {
            Type type = TestTypeLookup.Find("G3MM4.Gameplay.Prompts.Runtime.PromptTemplateRenderer");
            // Pick the (string, IReadOnlyDictionary<string,string>) overload
            // by matching the first parameter type.
            MethodInfo method = Array.Find(
                type.GetMethods(BindingFlags.Static | BindingFlags.Public),
                m => m.Name == "Render"
                     && m.GetParameters().Length == 2
                     && m.GetParameters()[0].ParameterType == typeof(string));

            Assert.NotNull(method,
                "PromptTemplateRenderer.Render(string, IReadOnlyDictionary<string,string>) should exist.");
            return (string)method.Invoke(null, new object[] { template, substitutions });
        }
    }
}
