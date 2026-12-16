using System;
using G3MM4.Shared;
using NUnit.Framework;

namespace G3MM4.Tests.Shared
{
    public class SharedMathTests
    {
        [Test]
        public void SmoothDamp_FirstStepMatchesUnityFormula()
        {
            // Worked by hand from Unity's published Mathf.SmoothDamp: omega = 2 / 0.45, x = omega / 60,
            // exp = 1 / (1 + x + 0.48x² + 0.235x³) = 0.928679, output = 1 - (1 + omega / 60) * exp.
            float v = 0f;
            float x = SmoothDamp.Step(0f, 1f, ref v, 0.45f, 1f / 60f);
            Assert.AreEqual(0.0025345, x, 1e-6);
            Assert.AreEqual(0.305735, v, 1e-4);
        }

        [Test]
        public void SmoothDamp_ConvergesWithoutOvershoot()
        {
            float v = 0f, x = 0f;
            for (int i = 0; i < 600; i++)
            {
                x = SmoothDamp.Step(x, 100f, ref v, 0.45f, 1f / 60f);
                Assert.LessOrEqual(x, 100f);
            }
            Assert.AreEqual(100f, x, 1e-3f);
        }

        [Test]
        public void Parallax_OffsetFollowsCameraFraction()
        {
            Assert.AreEqual(-15f, ParallaxMath.Offset(125f, 0f, -0.12f), 1e-4f);
            Assert.AreEqual(0f, ParallaxMath.Offset(-75f, -75f, 1f));
        }

        [Test]
        public void Parallax_CoverScale_NeverBelowDesignScale()
        {
            Assert.AreEqual(1.27f, ParallaxMath.CoverScale(1000f, 500f, 350f, 0f, 4000f, 1500f, 1.27f, 20f), 1e-5f);
        }

        [Test]
        public void Parallax_CoverScale_GrowsOnWideScreens()
        {
            // An ultrawide view of 2520 px plus 350 px of travel and 20 px slack over a 1920 px layer.
            float s = ParallaxMath.CoverScale(2520f, 748f, 350f, 0f, 1920f, 1080f, 1f, 20f);
            Assert.AreEqual((2520f + 350f + 20f) / 1920f, s, 1e-5f);
        }

        [Test]
        public void FrameAt_UniformFramesAndCycleOffset()
        {
            var durations = new float[36];
            Array.Fill(durations, 1f);
            var (frame, progress) = SpriteAnimationTiming.FrameAt(durations, 0.26f);
            Assert.AreEqual(9, frame);
            Assert.AreEqual(0.36f, progress, 1e-3f);
        }

        [Test]
        public void FrameAt_UnevenFramesAndWrap()
        {
            var durations = new[] { 1f, 3f };
            Assert.AreEqual((1, 0f), SpriteAnimationTiming.FrameAt(durations, 1.25f));
            Assert.AreEqual(0, SpriteAnimationTiming.FrameAt(new float[0], 0.5f).Frame);
        }

        [Test]
        public void UIMotion_Curves()
        {
            Assert.AreEqual(0f, UIMotionMath.FadeAlpha(0f, 0.6f));
            Assert.AreEqual(0.5f, UIMotionMath.FadeAlpha(0.3f, 0.6f), 1e-6f);
            Assert.AreEqual(1f, UIMotionMath.FadeAlpha(5f, 0.6f));
            Assert.AreEqual(1f, UIMotionMath.KenBurnsPhase(9f, 18f), 1e-6f);
            Assert.AreEqual(0f, UIMotionMath.KenBurnsPhase(18f, 18f), 1e-6f);
            Assert.AreEqual(1f - MathF.Exp(-16f / 60f), UIMotionMath.ExponentialLerpFactor(16f, 1f / 60f), 1e-6f);
        }

        [Test]
        public void RandomPitch_StaysInRangeEitherOrder()
        {
            var random = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                float p = UIMotionMath.RandomPitch(1.06f, 0.94f, random);
                Assert.That(p, Is.InRange(0.94f, 1.06f));
            }
            Assert.AreEqual(1.2f, UIMotionMath.RandomPitch(1.2f, 1.2f, random));
        }
    }
}
