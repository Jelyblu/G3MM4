using G3MM4.Interrogation;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class InterrogationWordBankTextTests
    {
        [Test]
        public void Append_SpacesWordsAndGluesPunctuation()
        {
            string t = InterrogationWordBankText.Append("", "who");
            t = InterrogationWordBankText.Append(t, "saw");
            t = InterrogationWordBankText.Append(t, "?");
            Assert.AreEqual("who saw?", t);
        }

        [Test]
        public void RemoveLast_DropsOneWordAndHandlesEmpty()
        {
            Assert.AreEqual("who saw", InterrogationWordBankText.RemoveLast("who saw the"));
            Assert.AreEqual("", InterrogationWordBankText.RemoveLast("who"));
            Assert.AreEqual("", InterrogationWordBankText.RemoveLast(""));
        }
    }
}
