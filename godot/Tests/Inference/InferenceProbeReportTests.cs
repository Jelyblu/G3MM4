using System.Collections.Generic;
using G3MM4.Inference.Diagnostics;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// Locks the Android device test report: it is what the person testing
    /// pastes back, so a failed load must still say why and a long answer
    /// must stay short enough to read on a phone.
    /// </summary>
    public class InferenceProbeReportTests
    {
        [Test]
        public void Format_LoadFailure_ShowsErrorAndSkipsRuns()
        {
            string report = Format("MediaPipeEngine", "Models/x.task", 3.5, "model not found", 0, NewRuns());

            StringAssert.Contains("Carga: FALLÓ tras 3.50 s", report);
            StringAssert.Contains("Error: model not found", report);
            StringAssert.DoesNotContain("Resultado:", report);
        }

        [Test]
        public void Format_CountsOnlySuccessfulRuns()
        {
            var runs = NewRuns();
            runs.Add(NewRun("Corto", 0.8, 2.0, "Hello detective.", null));
            runs.Add(NewRun("Pista", -1, 120, "", "timeout"));

            string report = Format("MediaPipeEngine", "Models/x.task", 12, null, 2048 * 1024, runs);

            StringAssert.Contains("Memoria del proceso: 2048 MB", report);
            StringAssert.Contains("[Corto] primer token 0.80 s, total 2.00 s, 8.0 car/s", report);
            StringAssert.Contains("[Pista] ERROR: timeout", report);
            StringAssert.Contains("Resultado: 1/2 respuestas correctas", report);
        }

        [Test]
        public void Format_UnknownMemory_SaysNotAvailable()
        {
            string report = Format("OllamaEngine", "", 0.1, null, 0, NewRuns());
            StringAssert.Contains("Memoria del proceso: no disponible", report);
            StringAssert.Contains("Modelo: (no aplica)", report);
        }

        [Test]
        public void Sample_FlattensAndTruncatesLongAnswers()
        {
            int limit = InferenceProbeReport.SampleLength;

            string result = InferenceProbeReport.Sample("a\nb" + new string('x', limit * 2));

            Assert.AreEqual(limit + 3, result.Length);
            StringAssert.StartsWith("a b", result);
            StringAssert.EndsWith("...", result);
        }

        private static List<InferenceProbeRun> NewRuns() => new List<InferenceProbeRun>();

        private static InferenceProbeRun NewRun(string name, double first, double total, string response, string error) =>
            new InferenceProbeRun(name, first, total, response, error);

        private static string Format(string engine, string model, double load, string error, long memoryKb, List<InferenceProbeRun> runs) =>
            InferenceProbeReport.Format(engine, model, load, error, memoryKb, runs);
    }
}
