using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>The communicator's offline briefing (<c>ICaseData.BriefingForCommunicator</c>). Ported from Unity.</summary>
    public class CaseDataBriefingTests
    {
        [Test]
        public void UsesSpanishBriefing_WhenPresent()
        {
            var data = Create("The suspect broke the window.", "El sospechoso rompió la ventana.");
            Assert.AreEqual("El sospechoso rompió la ventana.", data.BriefingForCommunicator);
        }

        [Test]
        public void FallsBackToEnglish_WhenSpanishIsBlank()
        {
            var data = Create("The suspect broke the window.", "   ");
            Assert.AreEqual("The suspect broke the window.", data.BriefingForCommunicator);
        }

        [Test]
        public void IsEmpty_WhenBothAreMissing()
        {
            var data = Create(null, null);
            Assert.AreEqual("", data.BriefingForCommunicator);
        }

        private static FakeCaseData Create(string english, string spanish) =>
            new FakeCaseData { Briefing = english, BriefingSpanish = spanish };
    }
}
