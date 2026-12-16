using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class ReconstructionFeedbackTextTests
    {
        [Test]
        public void SimulationLine_ReplaysThePlayersSentenceLiterally()
        {
            string line = SimulationLine(new List<string> { "the", "window", "broke", "the", "suspect" });
            Assert.AreEqual("SIMULACIÓN: \"The window broke the suspect.\"", line);
        }

        [Test]
        public void Verdict_SuccessIncludesDesignerText()
        {
            object result = Evaluate(new List<string> { "kade", "sold", "it" }, "Kade sold it.");
            StringAssert.Contains("Kade vendió el módulo.", Verdict(result, "Kade vendió el módulo.", -1));
        }

        [Test]
        public void Verdict_FailureShowsScoreTrapsAndAttemptsLeft()
        {
            object result = Evaluate(new List<string> { "kade", "selled", "it" }, "Kade sold it.", new[] { "selled" });
            string verdict = Verdict(result, "", 2);
            StringAssert.Contains("2/3", verdict);
            StringAssert.Contains("selled", verdict);
            StringAssert.Contains("Intentos restantes: 2", verdict);
        }

        [Test]
        public void Verdict_NoAttemptsLeftSaysCollapsed()
        {
            object result = Evaluate(new List<string> { "it", "sold", "kade" }, "Kade sold it.");
            StringAssert.Contains("colapsó", Verdict(result, "", 0));
        }

        [Test]
        public void Verdict_UnlimitedAttemptsHidesCounter()
        {
            object result = Evaluate(new List<string> { "it", "sold", "kade" }, "Kade sold it.");
            StringAssert.DoesNotContain("Intentos", Verdict(result, "", -1));
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type FeedbackType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Reconstruction.Runtime.ReconstructionFeedbackText");

        private static string SimulationLine(List<string> words)
        {
            MethodInfo m = FeedbackType().GetMethod("BuildSimulationLine", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m);
            return (string)m.Invoke(null, new object[] { words });
        }

        private static string Verdict(object result, string successText, int attemptsLeft)
        {
            MethodInfo m = FeedbackType().GetMethod("BuildVerdict", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m);
            return (string)m.Invoke(null, new object[] { result, successText, attemptsLeft });
        }

        private static object Evaluate(List<string> player, string target, string[] traps = null)
        {
            Type t = TestTypeLookup.Find("G3MM4.Gameplay.Reconstruction.Runtime.ReconstructionEvaluator");
            MethodInfo m = t.GetMethod("Evaluate", BindingFlags.Static | BindingFlags.Public);
            return m.Invoke(null, new object[] { player, new[] { target }, traps });
        }
    }
}
