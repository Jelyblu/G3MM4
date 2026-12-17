using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    public class ModelLoadStatusTextTests
    {
        private sealed class Texts : IModelLoadTexts
        {
            public string Searching => "buscando";
            public string StartingEngine => "motor {BACKEND}";
            public string LoadingModel => "cargando {BACKEND} {TIME}";
            public string Ready => "listo {BACKEND} {TIME}";
            public string Failed => "falló";
            public string TimedOut => "sin respuesta en {MINUTES} min";
            public string LoadingHint => "paciencia";
            public string FallbackNote => "GPU falló ({ERROR})";
            public string FailedHint => "motivo: {ERROR}";
            public string WaitingWhileLoading => "aún carga {TIME}";
            public string WaitingAfterFailure => "caído";
        }

        [TestCase(0, "0:00")]
        [TestCase(7.9, "0:07")]
        [TestCase(83, "1:23")]
        [TestCase(725, "12:05")]
        [TestCase(3723, "1:02:03")]
        [TestCase(-5, "0:00")]
        public void Elapsed_is_minutes_and_seconds(double seconds, string expected) =>
            Assert.AreEqual(expected, ModelLoadStatusText.Elapsed(TimeSpan.FromSeconds(seconds)));

        [Test]
        public void Lines_follow_the_load()
        {
            var llm = new ScriptedOnDeviceLlm();
            var core = new OnDeviceEngineCore(llm) { MainThreadContext = null, ModelPathResolver = (p, pr, ct) => Task.FromResult(p) };
            var clock = new FakeClock();
            var loader = new OnDeviceModelLoader(core, clock.Read, TimeSpan.FromMinutes(5));
            var texts = new Texts();

            Assert.IsNull(ModelLoadStatusText.WaitingCaption(texts, loader), "idle (desktop): nothing to say");
            loader.Start("m", InferenceConfig.Default, new[] { AccelerationBackend.GPU, AccelerationBackend.CPU });
            Assert.AreEqual("buscando", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("paciencia", ModelLoadStatusText.Detail(texts, loader));
            loader.ReportNativeStage(OnDeviceLoadStage.LoadingModel);
            clock.Advance(65);
            Assert.AreEqual("cargando GPU 1:05", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("aún carga 1:05", ModelLoadStatusText.WaitingCaption(texts, loader));

            clock.Advance(240);
            loader.Tick();
            Assert.AreEqual("sin respuesta en 5 min", ModelLoadStatusText.StageLine(texts, loader));
            StringAssert.StartsWith("motivo: ", ModelLoadStatusText.Detail(texts, loader));
            Assert.AreEqual("caído", ModelLoadStatusText.WaitingCaption(texts, loader));

            loader.Rearm();
            llm.Finish();
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (loader.Stage != OnDeviceLoadStage.Ready && DateTime.UtcNow < deadline) { loader.Tick(); Thread.Sleep(2); }
            Assert.AreEqual("listo GPU 5:05", ModelLoadStatusText.StageLine(texts, loader));
            Assert.IsNull(ModelLoadStatusText.WaitingCaption(texts, loader));
            Assert.AreEqual("", ModelLoadStatusText.Detail(texts, loader));
        }
    }
}
