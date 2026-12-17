using G3MM4.Inference;
using NUnit.Framework;

namespace G3MM4.Tests.Inference
{
    /// <summary>A broken APK (stale or missing plugin) must not be blamed on the phone's GPU.</summary>
    public class OnDeviceBuildProblemTests
    {
        private const string StaleAar =
            "GPU load failed: The G3MM4LiteRtLm Android plugin speaks protocol 1, this build expects 3. Rebuild the AARs (godot/android/plugins).";

        [Test]
        public void A_stale_plugin_does_not_turn_the_gpu_off()
        {
            var settings = new OnDeviceSettings();
            Assert.IsFalse(settings.BlockGpu(StaleAar));
            Assert.IsNull(settings.GpuBlockedReason);
            Assert.IsFalse(settings.UsesCpuOnly);
        }

        [Test]
        public void A_real_gpu_failure_still_turns_it_off()
        {
            var settings = new OnDeviceSettings();
            Assert.IsTrue(settings.BlockGpu("GPU load failed: OpenCL not available"));
            Assert.IsTrue(settings.UsesCpuOnly);
        }

        [Test]
        public void A_block_left_by_a_broken_build_is_lifted_on_launch()
        {
            // The S24 Ultra's settings.cfg after the 2026-12-17 APK with old AARs.
            var settings = new OnDeviceSettings { GpuBlockedReason = StaleAar };
            Assert.IsTrue(settings.ForgetBuildProblemBlock());
            Assert.IsNull(settings.GpuBlockedReason);

            var real = new OnDeviceSettings { GpuBlockedReason = "the app closed inside GPU init" };
            Assert.IsFalse(real.ForgetBuildProblemBlock());
            Assert.IsNotNull(real.GpuBlockedReason);
        }
    }
}
