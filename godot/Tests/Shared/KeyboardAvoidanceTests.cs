using G3MM4.Shared;
using NUnit.Framework;

namespace G3MM4.Tests.Shared
{
    public class KeyboardAvoidanceTests
    {
        [Test]
        public void NoKeyboard_NoLift()
        {
            Assert.AreEqual(0f, KeyboardAvoidance.Lift(926f, 969f, 1080f, 0f, 16f));
        }

        [Test]
        public void CoveredField_LiftsExactlyAboveTheKeyboardPlusMargin()
        {
            // The interrogation input at 1920×1080 under a 45% keyboard (top at 594).
            Assert.AreEqual(391f, KeyboardAvoidance.Lift(926f, 969f, 594f, 486f, 16f));
        }

        [Test]
        public void VisibleField_DoesNotMove()
        {
            Assert.AreEqual(0f, KeyboardAvoidance.Lift(100f, 170f, 594f, 486f, 16f));
        }

        [Test]
        public void HugeKeyboard_NeverPushesTheFieldAboveTheScreen()
        {
            Assert.AreEqual(926f, KeyboardAvoidance.Lift(926f, 969f, 50f, 1030f, 16f));
        }

        [Test]
        public void ScreenToCanvas_DividesByTheStretchScale()
        {
            // A 1080-pixel-tall phone screen drawing 1080 canvas units: scale 1.
            Assert.AreEqual(486f, KeyboardAvoidance.ScreenToCanvas(486f, 1f));
            // A 1440-pixel-tall screen: 648 px of keyboard are 486 canvas units.
            Assert.AreEqual(486f, KeyboardAvoidance.ScreenToCanvas(648f, 1440f / 1080f), 1e-3f);
            Assert.AreEqual(100f, KeyboardAvoidance.ScreenToCanvas(100f, 0f));
        }
    }
}
