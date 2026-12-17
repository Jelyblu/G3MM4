using System.Linq;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    public class GenerationTimerTests
    {
        [Test]
        public void Measures_first_token_and_rate_after_it()
        {
            var clock = new FakeClock();
            var timer = new GenerationTimer(clock.Read);
            clock.Advance(1.5);
            timer.Chunk("Hel");
            clock.Advance(1);
            timer.Chunk("");
            for (int i = 0; i < 20; i++) timer.Chunk("x");
            clock.Advance(1);
            timer.Finish();
            Assert.AreEqual(1.5, timer.TimeToFirstToken.Value.TotalSeconds, 1e-9);
            Assert.AreEqual(21, timer.Chunks);
            Assert.AreEqual(10.0, timer.TokensPerSecond.Value, 1e-9);
            StringAssert.Contains("first token 1.50 s", timer.Summary("reply"));
            StringAssert.Contains("10.0 tokens/s", timer.Summary("reply"));
        }

        [Test]
        public void No_tokens_means_no_rate()
        {
            var clock = new FakeClock();
            var timer = new GenerationTimer(clock.Read);
            timer.Finish();
            Assert.IsNull(timer.TimeToFirstToken);
            Assert.IsNull(timer.TokensPerSecond);
            StringAssert.Contains("first token none", timer.Summary("reply"));
        }

        [Test]
        public void The_report_keeps_header_and_llm_lines_and_cuts_the_oldest_log()
        {
            var book = new LlmLogBook(capacity: 3);
            for (int i = 0; i < 5; i++) book.Add("line " + i);
            CollectionAssert.AreEqual(new[] { "line 2", "line 3", "line 4" }, book.Lines());

            string tail = string.Join("\n", Enumerable.Range(0, 400).Select(i => $"log {i:000}")) + "\n";
            string report = LlmLogBook.BuildReport(new[] { "Device: X" }, book.Lines(), tail, 600);
            Assert.LessOrEqual(report.Length, 600);
            StringAssert.StartsWith("Device: X\n", report);
            StringAssert.Contains("line 4", report);
            StringAssert.Contains("log 399", report);
            StringAssert.DoesNotContain("log 000", report);
            StringAssert.DoesNotContain("\nog ", report);
        }

        [Test]
        public void Too_many_llm_lines_lose_the_oldest_never_the_header()
        {
            var lines = Enumerable.Range(0, 50).Select(i => $"llm {i:00} " + new string('x', 40)).ToArray();
            string report = LlmLogBook.BuildReport(new[] { "Device: X", "Model: Y" }, lines, "tail", 800);
            Assert.LessOrEqual(report.Length, 800);
            StringAssert.StartsWith("Device: X\nModel: Y\n", report);
            StringAssert.Contains("llm 49", report);
            StringAssert.DoesNotContain("llm 00", report);
        }
    }
}
