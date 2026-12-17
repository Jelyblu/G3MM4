using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    public class OnDeviceModelLoaderTests
    {
        private static readonly AccelerationBackend[] GpuThenCpu = { AccelerationBackend.GPU, AccelerationBackend.CPU };

        private ScriptedOnDeviceLlm _llm;
        private OnDeviceEngineCore _core;
        private FakeClock _clock;
        private OnDeviceModelLoader _loader;
        private bool _fileMissing;

        [SetUp]
        public void SetUp()
        {
            _llm = new ScriptedOnDeviceLlm();
            _fileMissing = false;
            _core = new OnDeviceEngineCore(_llm)
            {
                MainThreadContext = null,
                ModelPathResolver = (path, progress, ct) =>
                {
                    if (_fileMissing) throw new FileNotFoundException("not there", path);
                    return Task.FromResult("/abs/" + path);
                }
            };
            _clock = new FakeClock();
            _loader = new OnDeviceModelLoader(_core, _clock.Read, TimeSpan.FromMinutes(5));
        }

        [TearDown]
        public void TearDown()
        {
            // Release any load a test left blocked.
            for (int i = 0; i < 4; i++) _llm.Finish();
        }

        private void TickUntil(Func<bool> done)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (!done())
            {
                _loader.Tick();
                if (DateTime.UtcNow > deadline) Assert.Fail($"timed out in stage {_loader.Stage}");
                Thread.Sleep(2);
            }
        }

        private void WaitForLoads(int count) => TickUntil(() => _llm.Loads.Count >= count);

        [Test]
        public void A_slow_load_goes_through_the_stages_and_counts_time()
        {
            Assert.IsTrue(_loader.Start("m.litertlm", InferenceConfig.Default, GpuThenCpu));
            WaitForLoads(1);
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.StartingEngine);
            Assert.AreEqual(AccelerationBackend.GPU, _loader.Backend);
            Assert.AreEqual(ModelLoadState.Loading, _core.State);

            _loader.ReportNativeStage(OnDeviceLoadStage.LoadingModel);
            Assert.AreEqual(OnDeviceLoadStage.LoadingModel, _loader.Stage);
            _clock.Advance(42);
            Assert.AreEqual(42, _loader.Elapsed.TotalSeconds, 0.001);

            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            Assert.AreEqual(ModelLoadState.Ready, _core.State);
            Assert.AreEqual(42, _loader.LoadTime.Value.TotalSeconds, 0.001);
            _clock.Advance(100);
            Assert.AreEqual(42, _loader.Elapsed.TotalSeconds, 0.001, "elapsed freezes once ready");
        }

        [Test]
        public void Asking_again_while_loading_or_loaded_does_not_load_twice()
        {
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            Assert.IsFalse(_loader.Start("m", InferenceConfig.Default, GpuThenCpu));
            WaitForLoads(1);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            Assert.IsFalse(_loader.Start("m", InferenceConfig.Default, GpuThenCpu));
            Assert.AreEqual(1, _llm.Loads.Count);
            Assert.AreEqual(0, _llm.Disposals);
        }

        [Test]
        public void A_GPU_failure_falls_back_to_CPU()
        {
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            WaitForLoads(1);
            _llm.Finish(new InvalidOperationException("OpenCL not found"));
            WaitForLoads(2);
            Assert.AreEqual(AccelerationBackend.CPU, _loader.Backend);
            Assert.IsTrue(_loader.IsLoading);
            StringAssert.Contains("OpenCL not found", _loader.FallbackReason);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            CollectionAssert.AreEqual(GpuThenCpu, _llm.Loads.ToArray());
        }

        [Test]
        public void When_every_backend_fails_it_fails_with_the_reason()
        {
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            WaitForLoads(1);
            _llm.Finish(new InvalidOperationException("gpu broke"));
            WaitForLoads(2);
            _llm.Finish(new InvalidOperationException("cpu broke"));
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Failed);
            Assert.AreEqual(OnDeviceLoadFailure.Error, _loader.Failure);
            Assert.AreEqual("cpu broke", _loader.Error);
            Assert.IsFalse(_loader.IsBusy);

            Assert.IsTrue(_loader.Start("m", InferenceConfig.Default, new[] { AccelerationBackend.CPU }), "REINTENTAR starts over");
            WaitForLoads(3);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
        }

        [Test]
        public void A_load_past_the_timeout_shows_failed_and_a_late_answer_still_counts()
        {
            _loader.Start("m", InferenceConfig.Default, new[] { AccelerationBackend.CPU });
            WaitForLoads(1);
            _clock.Advance(299);
            _loader.Tick();
            Assert.IsTrue(_loader.IsLoading);
            _clock.Advance(2);
            Assert.IsTrue(_loader.Tick());
            Assert.AreEqual(OnDeviceLoadStage.Failed, _loader.Stage);
            Assert.AreEqual(OnDeviceLoadFailure.Timeout, _loader.Failure);
            Assert.IsTrue(_loader.IsBusy, "the native load keeps running");
            Assert.IsFalse(_loader.Start("m", InferenceConfig.Default, GpuThenCpu), "no second load on top of it");

            Assert.IsTrue(_loader.Rearm());
            Assert.IsTrue(_loader.IsLoading);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            Assert.AreEqual(1, _llm.Loads.Count);
        }

        [Test]
        public void A_missing_file_is_not_installed_rather_than_failed()
        {
            _fileMissing = true;
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            TickUntil(() => !_loader.IsBusy);
            Assert.AreEqual(OnDeviceLoadStage.NotInstalled, _loader.Stage);
            Assert.AreEqual(0, _llm.Loads.Count);

            _fileMissing = false;
            Assert.IsTrue(_loader.Start("m", InferenceConfig.Default, GpuThenCpu), "the download finishing starts it");
            WaitForLoads(1);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
        }

        [Test]
        public void Attempt_hooks_bracket_each_backend()
        {
            var log = new System.Collections.Generic.List<string>();
            _loader.AttemptStarting = b => log.Add("start " + b);
            _loader.AttemptEnded = b => log.Add("end " + b);
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            WaitForLoads(1);
            _llm.Finish(new Exception("x"));
            WaitForLoads(2);
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            CollectionAssert.AreEqual(new[] { "start GPU", "end GPU", "start CPU", "end CPU" }, log);
        }

        [Test]
        public void Backend_policy_tries_GPU_then_CPU_unless_told_otherwise()
        {
            CollectionAssert.AreEqual(GpuThenCpu, OnDeviceBackendPolicy.Attempts(AccelerationBackend.Auto, false));
            CollectionAssert.AreEqual(GpuThenCpu, OnDeviceBackendPolicy.Attempts(AccelerationBackend.GPU, false));
            CollectionAssert.AreEqual(new[] { AccelerationBackend.CPU }, OnDeviceBackendPolicy.Attempts(AccelerationBackend.CPU, false));
            CollectionAssert.AreEqual(new[] { AccelerationBackend.CPU }, OnDeviceBackendPolicy.Attempts(AccelerationBackend.Auto, true));
        }

        [Test]
        public void A_GPU_load_that_fails_is_reported_before_the_fallback()
        {
            var failed = new System.Collections.Generic.List<string>();
            _loader.AttemptFailed = (backend, error) => failed.Add($"{backend}: {error}");
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            _llm.Finish(new InvalidOperationException("no OpenCL"));
            WaitForLoads(2);
            CollectionAssert.AreEqual(new[] { "GPU: no OpenCL" }, failed);
        }

        [Test]
        public void A_hung_GPU_load_is_known_and_forget_waits_for_it()
        {
            _loader.Start("m", InferenceConfig.Default, GpuThenCpu);
            WaitForLoads(1);
            _clock.Advance(301);
            _loader.Tick();
            Assert.IsTrue(_loader.GpuHung);
            _loader.Forget();
            Assert.AreEqual(OnDeviceLoadStage.Failed, _loader.Stage, "no restart while the native call runs");
            _llm.Finish(new InvalidOperationException("late GPU failure"));
            WaitForLoads(2);
            Assert.IsFalse(_loader.GpuHung, "the late failure moves on to CPU");
            _llm.Finish();
            TickUntil(() => _loader.Stage == OnDeviceLoadStage.Ready);
            _loader.Forget();
            Assert.AreEqual(OnDeviceLoadStage.Idle, _loader.Stage);
            Assert.IsTrue(_loader.WouldStart, "after Forget a backend switch can load again");
        }
    }
}
