using System.Reflection;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace G3MM4.Tests
{
    /// <summary>The communicator's offline briefing (<c>CaseData.BriefingForCommunicator</c>).</summary>
    public class CaseDataBriefingTests
    {
        [Test]
        public void UsesSpanishBriefing_WhenPresent()
        {
            var data = Create("The suspect broke the window.", "El sospechoso rompió la ventana.");
            try { Assert.AreEqual("El sospechoso rompió la ventana.", Read(data)); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void FallsBackToEnglish_WhenSpanishIsBlank()
        {
            var data = Create("The suspect broke the window.", "   ");
            try { Assert.AreEqual("The suspect broke the window.", Read(data)); }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void IsEmpty_WhenBothAreMissing()
        {
            var data = Create(null, null);
            try { Assert.AreEqual("", Read(data)); }
            finally { Object.DestroyImmediate(data); }
        }

        private static Object Create(string english, string spanish)
        {
            var type = TestTypeLookup.Find("G3MM4.Gameplay.Cases.Data.CaseData");
            var data = UnityEngine.ScriptableObject.CreateInstance(type);
            type.GetField("_briefing", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(data, english);
            type.GetField("_briefingSpanish", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(data, spanish);
            return data;
        }

        private static string Read(Object data) =>
            (string)data.GetType().GetProperty("BriefingForCommunicator").GetValue(data);
    }
}
