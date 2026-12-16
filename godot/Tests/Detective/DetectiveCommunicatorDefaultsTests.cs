using G3MM4.Detective;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>Read rules of the communicator config: hints never negative, persona never blank.</summary>
    public class DetectiveCommunicatorDefaultsTests
    {
        [Test]
        public void Hints_ClampAtZero() => Assert.AreEqual(0, DetectiveCommunicatorDefaults.ClampHints(-2));

        [Test]
        public void BlankPersona_FallsBackToDefault() =>
            Assert.AreEqual(DetectiveCommunicatorDefaults.Persona, DetectiveCommunicatorDefaults.PersonaOrDefault(" \n"));

        [Test]
        public void CustomPersona_IsKept() =>
            Assert.AreEqual("Marius v2", DetectiveCommunicatorDefaults.PersonaOrDefault("Marius v2"));
    }
}
