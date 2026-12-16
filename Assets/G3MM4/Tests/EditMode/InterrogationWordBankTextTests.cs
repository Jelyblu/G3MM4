using NUnit.Framework;

namespace G3MM4.Tests
{
    public class InterrogationWordBankTextTests
    {
        private const string Type = "G3MM4.Gameplay.Interrogation.Runtime.InterrogationWordBankText";

        [Test]
        public void Append_SpacesWordsAndGluesPunctuation()
        {
            string t = Call("Append", "", "who");
            t = Call("Append", t, "saw");
            t = Call("Append", t, "?");
            Assert.AreEqual("who saw?", t);
        }

        [Test]
        public void RemoveLast_DropsOneWordAndHandlesEmpty()
        {
            Assert.AreEqual("who saw", Call("RemoveLast", "who saw the"));
            Assert.AreEqual("", Call("RemoveLast", "who"));
            Assert.AreEqual("", Call("RemoveLast", ""));
        }

        private static string Call(string method, params object[] args) =>
            (string)TestTypeLookup.Find(Type).GetMethod(method).Invoke(null, args);
    }
}
