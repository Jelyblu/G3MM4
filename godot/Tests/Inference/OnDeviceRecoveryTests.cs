using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>Settings, crash markers and the GPU reply watch of the on-device model.</summary>
    public class OnDeviceRecoveryTests
    {
        private static readonly AccelerationBackend[] GpuThenCpu = { AccelerationBackend.GPU, AccelerationBackend.CPU };
        private static readonly AccelerationBackend[] CpuOnly = { AccelerationBackend.CPU };

        [Test]
        public void Settings_choose_the_backends()
        {
            var settings = new OnDeviceSettings();
            CollectionAssert.AreEqual(GpuThenCpu, settings.Attempts(AccelerationBackend.Auto));
            CollectionAssert.AreEqual(CpuOnly, settings.Attempts(AccelerationBackend.CPU), "the designer's CPU wins");
            settings.UseCpu();
            CollectionAssert.AreEqual(CpuOnly, settings.Attempts(AccelerationBackend.Auto));
            settings.TryGpu();
            settings.GpuBlockedReason = "GPU load failed";
            CollectionAssert.AreEqual(CpuOnly, settings.Attempts(AccelerationBackend.Auto));
            settings.TryGpu();
            Assert.IsNull(settings.GpuBlockedReason, "PROBAR GPU clears the block");
            CollectionAssert.AreEqual(GpuThenCpu, settings.Attempts(AccelerationBackend.GPU));
        }

        [Test]
        public void Two_launches_dying_in_the_preload_hold_the_autostart()
        {
            var settings = new OnDeviceSettings();
            Assert.IsNull(settings.ApplyLaunchMarkers(false, null));
            Assert.IsNotNull(settings.ApplyLaunchMarkers(true, null));
            Assert.IsFalse(settings.HoldAutostart, "one crash may be bad luck");
            settings.ApplyLaunchMarkers(false, null);
            Assert.AreEqual(1, settings.CrashedPreloads, "a launch that never preloaded does not clear the count");
            StringAssert.Contains("will not start by itself", settings.ApplyLaunchMarkers(true, null));
            Assert.IsTrue(settings.HoldAutostart);
            settings.PreloadFinished();
            Assert.IsFalse(settings.HoldAutostart);
        }

        [Test]
        public void Dying_inside_a_GPU_call_turns_GPU_off()
        {
            var settings = new OnDeviceSettings();
            settings.ApplyLaunchMarkers(true, "the app closed inside GPU init");
            Assert.IsTrue(settings.UsesCpuOnly);
            Assert.AreEqual(1, settings.CrashedPreloads);
            StringAssert.Contains("GPU init", settings.GpuBlockedReason);
        }

        [Test]
        public void Call_marker_exists_only_while_armed_and_in_the_foreground()
        {
            var file = new List<string>();
            var marker = new CallMarker(what => file.Add(what), () => file.Clear());
            marker.Arm("GPU init");
            CollectionAssert.AreEqual(new[] { "GPU init" }, file);
            marker.Suspend();
            Assert.IsEmpty(file, "the background is not a crash");
            marker.Resume();
            CollectionAssert.AreEqual(new[] { "GPU init" }, file);
            marker.Disarm();
            Assert.IsEmpty(file);
            marker.Suspend();
            marker.Arm("late");
            Assert.IsEmpty(file, "armed in the background: written on return");
            marker.Resume();
            CollectionAssert.AreEqual(new[] { "late" }, file);
        }

        [Test]
        public void Call_marker_io_errors_are_reported_not_thrown()
        {
            string reported = null;
            var marker = new CallMarker(_ => throw new UnauthorizedAccessException("ro"), () => throw new UnauthorizedAccessException("ro"))
            {
                OnError = e => reported = e
            };
            Assert.DoesNotThrow(() => { marker.Arm("x"); marker.Disarm(); });
            StringAssert.Contains("ro", reported);
        }

        [Test]
        public void Gpu_watch_reports_empty_or_failed_replies_on_GPU_only()
        {
            var inner = new ScriptedOnDeviceLlm();
            var reasons = new List<string>();
            var written = new List<string>();
            var watch = new GpuWatchLlm(inner)
            {
                GpuReplyFailed = reasons.Add,
                Marker = new CallMarker(written.Add, () => written.Add("deleted"))
            };
            inner.Finish();
            watch.Load("m", new InferenceConfig { Backend = AccelerationBackend.GPU });
            inner.NextReply = "";
            watch.Generate("p", InferenceConfig.Default);
            CollectionAssert.AreEqual(new[] { "GPU reply", "deleted" }, written, "the marker wraps the reply");
            inner.NextReply = null;
            inner.FailReplies = true;
            Assert.Throws<InvalidOperationException>(() => watch.Generate("p", InferenceConfig.Default));
            Assert.AreEqual(2, reasons.Count);
            StringAssert.Contains("empty", reasons[0]);
            StringAssert.Contains("failed", reasons[1]);

            inner.FailReplies = false;
            var ct = new CancellationTokenSource();
            ct.Cancel();
            inner.NextReply = "";
            watch.GenerateStreaming("p", InferenceConfig.Default, _ => { }, ct.Token);
            Assert.AreEqual(2, reasons.Count, "a cancelled reply is not a GPU failure");

            inner.Finish();
            watch.Load("m", new InferenceConfig { Backend = AccelerationBackend.CPU });
            Assert.AreEqual("", watch.Generate("p", InferenceConfig.Default));
            Assert.AreEqual(2, reasons.Count, "on CPU nothing is watched");
        }
    }
}
