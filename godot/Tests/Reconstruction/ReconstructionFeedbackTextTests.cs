using System.Collections.Generic;
using G3MM4.Reconstruction;
using NUnit.Framework;
using NUnit.Framework.Legacy;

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
            ReconstructionResult result = Evaluate(new List<string> { "kade", "sold", "it" }, "Kade sold it.");
            StringAssert.Contains("Kade vendió el módulo.", Verdict(result, "Kade vendió el módulo.", -1));
        }

        [Test]
        public void Verdict_FailureShowsScoreTrapsAndAttemptsLeft()
        {
            ReconstructionResult result = Evaluate(new List<string> { "kade", "selled", "it" }, "Kade sold it.", new[] { "selled" });
            string verdict = Verdict(result, "", 2);
            StringAssert.Contains("2/3", verdict);
            StringAssert.Contains("selled", verdict);
            StringAssert.Contains("Intentos restantes: 2", verdict);
        }

        [Test]
        public void Verdict_NoAttemptsLeftSaysCollapsed()
        {
            ReconstructionResult result = Evaluate(new List<string> { "it", "sold", "kade" }, "Kade sold it.");
            StringAssert.Contains("colapsó", Verdict(result, "", 0));
        }

        [Test]
        public void Verdict_UnlimitedAttemptsHidesCounter()
        {
            ReconstructionResult result = Evaluate(new List<string> { "it", "sold", "kade" }, "Kade sold it.");
            StringAssert.DoesNotContain("Intentos", Verdict(result, "", -1));
        }

        private static string SimulationLine(List<string> words) => ReconstructionFeedbackText.BuildSimulationLine(words);

        private static string Verdict(ReconstructionResult result, string successText, int attemptsLeft) =>
            ReconstructionFeedbackText.BuildVerdict(result, successText, attemptsLeft);

        private static ReconstructionResult Evaluate(List<string> player, string target, string[] traps = null) =>
            ReconstructionEvaluator.Evaluate(player, new[] { target }, traps);
    }
}
